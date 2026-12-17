//
//  LocalSession.swift
//  ParamonNetwork
//  Created by 山田大陽 on 2026/12/12.
//

import Foundation
import Network

/// 状態へのアクセスと Network.framework のコールバックを同じキューにそろえる。
final class LocalSession: @unchecked Sendable {
    static let serviceType = "_paramon._tcp"
    private static let frameLimit = 65536
    private static let protocolVersion = 4

    private enum Role {
        case idle
        case host(room: String, player: String)
        case guest(player: String)
    }

    private enum State: String {
        case idle = "Idle"
        case hosting = "Hosting"
        case browsing = "Browsing"
        case connecting = "Connecting"
        case connected = "Connected"
        case disconnected = "Disconnected"
        case failed = "Failed"
    }

    private let queue = DispatchQueue(label: "jp.paramon.local-session")
    private var events: [Event] = []
    private var role = Role.idle
    private var state = State.idle
    private var listener: NWListener?
    private var browser: NWBrowser?
    private var connection: NWConnection?
    private var pendingMatch: Message?
    private var endpoints: [String: NWEndpoint] = [:]

    func host(room: String, player: String) {
        queue.sync {
            reset()
            role = .host(room: room, player: player)
            startHost(room: room)
        }
    }

    func browse(player: String) {
        queue.sync {
            reset()
            role = .guest(player: player)
            startBrowser()
        }
    }

    func join(roomID: String) {
        queue.sync {
            guard case .guest = role, state == .browsing else { return }
            guard let endpoint = endpoints[roomID] else {
                setState(.browsing, error: "部屋が見つかりません。もう一度選んでください。")
                return
            }
            closeBrowser()
            attach(NWConnection(to: endpoint, using: Self.tcpParameters()))
        }
    }

    func retry() {
        queue.sync {
            guard state == .failed || state == .disconnected else { return }
            reset()
            switch role {
            case .idle:
                setState(.idle)
            case let .host(room, _):
                startHost(room: room)
            case .guest:
                startBrowser()
            }
        }
    }

    func stop() {
        queue.sync {
            reset()
            role = .idle
            setState(.idle)
        }
    }

    func poll() -> Event? {
        queue.sync { events.isEmpty ? nil : events.removeFirst() }
    }

    func startMatch(seed: Int32, settings: String) {
        queue.sync {
            guard case .host = role, state == .connected, pendingMatch == nil else { return }
            let id = UUID()
            let match = Message(kind: .match, matchID: id, seed: seed, payload: settings)
            guard send(match) else { return }
            pendingMatch = match
            queue.asyncAfter(deadline: .now() + 10) { [weak self] in
                guard let self, pendingMatch?.matchID == id else { return }
                fail("対戦開始を相手に確認できませんでした。")
            }
        }
    }

    func sendAction(_ action: String) {
        queue.sync {
            guard state == .connected else { return }
            _ = send(Message(kind: .action, payload: action))
        }
    }

    private static func tcpParameters() -> NWParameters {
        let tcp = NWProtocolTCP.Options()
        tcp.enableKeepalive = true
        tcp.keepaliveIdle = 10
        tcp.keepaliveInterval = 3
        tcp.keepaliveCount = 3
        return NWParameters(tls: nil, tcp: tcp)
    }

    private func startHost(room: String) {
        do {
            let listener = try NWListener(using: Self.tcpParameters())
            self.listener = listener
            listener.service = NWListener.Service(name: room, type: Self.serviceType)
            listener.stateUpdateHandler = { [weak self, weak listener] newState in
                guard let self, let listener, self.listener === listener else { return }
                switch newState {
                case .ready, .setup, .cancelled:
                    break
                case let .waiting(error), let .failed(error):
                    fail(error)
                @unknown default:
                    fail("部屋を作れませんでした。")
                }
            }
            listener.newConnectionHandler = { [weak self, weak listener] connection in
                guard let self, let listener, self.listener === listener, self.connection == nil else {
                    connection.cancel()
                    return
                }
                self.listener = nil
                listener.cancel()
                attach(connection)
            }
            setState(.hosting)
            listener.start(queue: queue)
        } catch {
            fail("部屋を作れませんでした。")
        }
    }

    private func startBrowser() {
        let browser = NWBrowser(for: .bonjour(type: Self.serviceType, domain: nil), using: Self.tcpParameters())
        self.browser = browser
        browser.stateUpdateHandler = { [weak self, weak browser] newState in
            guard let self, let browser, self.browser === browser else { return }
            switch newState {
            case .ready, .setup, .cancelled:
                break
            case let .waiting(error):
                if case .dns(-65570) = error { fail(error) }
            case let .failed(error):
                fail(error)
            @unknown default:
                fail("部屋を探せませんでした。")
            }
        }
        browser.browseResultsChangedHandler = { [weak self, weak browser] results, _ in
            guard let self, let browser, self.browser === browser else { return }
            updateRooms(results)
        }
        setState(.browsing)
        browser.start(queue: queue)
    }

    private func updateRooms(_ results: Set<NWBrowser.Result>) {
        endpoints.removeAll()
        var rooms: [String: Room] = [:]
        for result in results {
            guard case let .service(name, type, domain, _) = result.endpoint else { continue }
            let id = "\(domain)\(type)/\(name)"
            endpoints[id] = result.endpoint
            rooms[id] = Room(id: id, name: name)
        }
        events.append(Event(kind: "rooms", rooms: rooms.values.sorted { $0.id < $1.id }))
    }

    private func attach(_ connection: NWConnection) {
        self.connection = connection
        setState(.connecting)
        connection.stateUpdateHandler = { [weak self, weak connection] newState in
            guard let self, let connection, self.connection === connection else { return }
            switch newState {
            case .ready:
                exchangeHello(on: connection)
            case .waiting, .preparing, .setup, .cancelled:
                break
            case .failed:
                connectionEnded()
            @unknown default:
                connectionEnded()
            }
        }
        queue.asyncAfter(deadline: .now() + 10) { [weak self, weak connection] in
            guard let self, let connection, self.connection === connection, state == .connecting else { return }
            fail("相手に接続できませんでした。")
        }
        connection.start(queue: queue)
    }

    private func connectionEnded() {
        let wasConnected = state == .connected
        closeTransport()
        setState(wasConnected ? .disconnected : .failed, error: wasConnected
            ? "相手との接続が切れました。"
            : "相手に接続できませんでした。")
    }

    private func fail(_ error: NWError) {
        if case .dns(-65570) = error {
            fail("設定で Par,Mon! のローカルネットワークへのアクセスを許可してください。")
        } else {
            fail("ローカルネットワークに接続できませんでした。")
        }
    }

    private func fail(_ message: String) {
        closeTransport()
        setState(.failed, error: message)
    }

    private func setState(_ state: State, peerName: String = "", error: String = "") {
        self.state = state
        events.append(Event(kind: "state", state: state.rawValue, peerName: peerName, error: error))
    }

    private func closeBrowser() {
        browser?.cancel()
        browser = nil
        endpoints.removeAll()
    }

    private func closeTransport() {
        pendingMatch = nil
        closeBrowser()
        listener?.cancel()
        listener = nil
        connection?.cancel()
        connection = nil
    }

    private func reset() {
        closeTransport()
        events.removeAll()
    }
}

extension LocalSession {
    struct Room: Codable {
        let id: String
        let name: String
    }

    struct Event: Codable {
        let kind: String
        var state: String?
        var peerName: String?
        var error: String?
        var rooms: [Room]?
        var seed: Int32?
        var payload: String?
    }

    private enum MessageKind: String, Codable {
        case hello, match, matchAck, action
    }

    private struct Message: Codable {
        let kind: MessageKind
        var version: Int?
        var name: String?
        var matchID: UUID?
        var seed: Int32?
        var payload: String?
    }

    private func exchangeHello(on connection: NWConnection) {
        let player: String
        switch role {
        case .idle:
            return
        case let .host(_, name), let .guest(name):
            player = name
        }
        if send(Message(kind: .hello, version: Self.protocolVersion, name: player)) {
            receiveHeader(on: connection)
        }
    }

    private func receiveHeader(on connection: NWConnection) {
        connection.receive(
            minimumIncompleteLength: 4,
            maximumLength: 4
        ) { [weak self, weak connection] data, _, _, error in
            guard let self, let connection, self.connection === connection else { return }
            guard error == nil, let data, data.count == 4 else {
                connectionEnded()
                return
            }
            let size = data.reduce(0) { ($0 << 8) | Int($1) }
            guard (1 ... Self.frameLimit).contains(size) else {
                fail("対戦データの形式が違います。")
                return
            }
            receiveMessage(on: connection, size: size)
        }
    }

    private func receiveMessage(on connection: NWConnection, size: Int) {
        connection.receive(
            minimumIncompleteLength: size,
            maximumLength: size
        ) { [weak self, weak connection] data, _, _, error in
            guard let self, let connection, self.connection === connection else { return }
            guard error == nil, let data, data.count == size else {
                connectionEnded()
                return
            }
            guard let message = try? JSONDecoder().decode(Message.self, from: data), accept(message) else {
                fail("対戦データの形式が違います。")
                return
            }
            receiveHeader(on: connection)
        }
    }

    private func accept(_ message: Message) -> Bool {
        switch message.kind {
        case .hello:
            guard state == .connecting, message.version == Self.protocolVersion,
                  let name = message.name, !name.isEmpty else { return false }
            setState(.connected, peerName: name)
        case .match:
            guard case .guest = role, state == .connected, let id = message.matchID,
                  let seed = message.seed, let payload = message.payload,
                  send(Message(kind: .matchAck, matchID: id))
            else { return false }
            events.append(Event(kind: "match", seed: seed, payload: payload))
        case .matchAck:
            guard case .host = role, state == .connected, let match = pendingMatch,
                  let id = message.matchID, match.matchID == id
            else { return false }
            pendingMatch = nil
            events.append(Event(kind: "match", seed: match.seed, payload: match.payload))
        case .action:
            guard state == .connected, let payload = message.payload else { return false }
            events.append(Event(kind: "action", payload: payload))
        }
        return true
    }

    private func send(_ message: Message) -> Bool {
        guard let connection, let data = try? JSONEncoder().encode(message) else { return false }
        guard data.count <= Self.frameLimit else {
            fail("対戦データが大きすぎます。")
            return false
        }
        var size = UInt32(data.count).bigEndian
        var frame = withUnsafeBytes(of: &size) { Data($0) }
        frame.append(data)
        connection.send(content: frame, completion: .contentProcessed { [weak self, weak connection] error in
            guard let self, let connection, self.connection === connection, error != nil else { return }
            connectionEnded()
        })
        return true
    }
}
