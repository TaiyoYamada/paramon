//
//  LocalSessionTests.swift
//  ParamonNetworkTests
//  Created by 山田大陽 on 2026/12/12.
//

import Foundation
import Network
@testable import ParamonNetwork
import XCTest

final class LocalSessionTests: XCTestCase {
    func testBonjourJoinMatchActionsAndRetry() async throws {
        let host = LocalSession()
        let guest = LocalSession()
        defer {
            guest.stop()
            host.stop()
        }

        let roomName = "パラモン-" + String(UUID().uuidString.prefix(8))
        host.host(room: roomName, player: "ホスト")
        guest.browse(player: "ゲスト")

        let room = try await findRoom(roomName, on: guest)
        guest.join(roomID: room.id)
        let hostConnection = try await wait(on: host) { $0.state == "Connected" }
        let guestConnection = try await wait(on: guest) { $0.state == "Connected" }
        XCTAssertEqual(hostConnection.peerName, "ゲスト")
        XCTAssertEqual(guestConnection.peerName, "ホスト")

        let guestSettings = matchProfile(name: "ゲスト", policy: [0, 1, 2, 3, 0, 1, 2, 3])
        guest.sendAction(guestSettings)
        try await expectAction(guestSettings, on: host)

        let settings = matchProfile(name: "ホスト", policy: [3, 2, 1, 0, 3, 2, 1, 0])
        host.startMatch(seed: -2026, settings: settings)
        let hostMatch = try await wait(on: host) { $0.kind == "match" }
        let guestMatch = try await wait(on: guest) { $0.kind == "match" }
        XCTAssertEqual(hostMatch.seed, -2026)
        XCTAssertEqual(guestMatch.seed, hostMatch.seed)
        XCTAssertEqual(hostMatch.payload, settings)
        XCTAssertEqual(guestMatch.payload, hostMatch.payload)

        let action = #"{"行動":"交代"}"#
        host.sendAction(action)
        try await expectAction(action, on: guest)

        host.startMatch(seed: 2026, settings: settings)
        let rematch = try await wait(on: guest) { $0.kind == "match" }
        let hostRematch = try await wait(on: host) { $0.kind == "match" }
        XCTAssertEqual(rematch.seed, 2026)
        XCTAssertEqual(hostRematch.seed, rematch.seed)
        XCTAssertEqual(hostRematch.payload, rematch.payload)

        host.stop()
        _ = try await wait(on: guest) { $0.state == "Disconnected" }
        guest.retry()
        _ = try await wait(on: guest) { $0.state == "Browsing" }

        host.host(room: roomName, player: "ホスト")
        let reopened = try await findRoom(roomName, on: guest)
        guest.join(roomID: reopened.id)
        _ = try await wait(on: guest) { $0.state == "Connected" }
        _ = try await wait(on: host) { $0.state == "Connected" }

        guest.stop()
        _ = try await wait(on: host) { $0.state == "Disconnected" }
        host.retry()
        _ = try await wait(on: host) { $0.state == "Hosting" }
        guest.browse(player: "ゲスト")
        _ = try await findRoom(roomName, on: guest)
    }

    func testVersion1HelloClosesConnection() async throws {
        try await expectRejection(of: #"{"kind":"hello","version":1,"name":"ゲスト"}"#)
    }

    func testVersion2HelloClosesConnection() async throws {
        try await expectRejection(of: #"{"kind":"hello","version":2,"name":"ゲスト"}"#)
    }

    func testVersion3HelloClosesConnection() async throws {
        try await expectRejection(of: #"{"kind":"hello","version":3,"name":"ゲスト"}"#)
    }

    func testMatchBeforeHelloClosesConnection() async throws {
        try await expectRejection(of: #"{"kind":"match","seed":42}"#)
    }

    func testHostDoesNotStartMatchWhenGuestDisconnectsWithoutAcknowledgment() async throws {
        let host = LocalSession()
        let roomName = "パラモン-" + String(UUID().uuidString.prefix(8))
        host.host(room: roomName, player: "ホスト")
        let endpoint = NWEndpoint.service(
            name: roomName, type: LocalSession.serviceType, domain: "local.", interface: nil
        )
        let connection = NWConnection(to: endpoint, using: .tcp)
        defer {
            connection.cancel()
            host.stop()
        }

        connection.start(queue: .global())
        send(#"{"kind":"hello","version":4,"name":"ゲスト"}"#, to: connection)
        _ = try await wait(on: host) { $0.state == "Connected" }

        host.startMatch(seed: 42, settings: "{}")
        send(#"{"kind":"action","payload":"受領確認なし"}"#, to: connection)
        _ = try await wait(on: host) { event in
            XCTAssertNotEqual(event.kind, "match")
            return event.kind == "action"
        }

        connection.cancel()
        _ = try await wait(on: host) { event in
            XCTAssertNotEqual(event.kind, "match")
            return event.state == "Disconnected"
        }
    }

    private func matchProfile(name: String, policy: [Int]) -> String {
        let choices = policy.map(String.init).joined(separator: ",")
        return """
        {"Version":2,"Name":"\(name)","Settings":{"Policy":[\(choices)],"PreferredDistance":3.4,
        "ChargeTime":0.6,"BurstShots":3,"InterruptThreshold":12,"GuardThreshold":9,"DodgeDistance":1.4,
        "GuardDuration":0.5,"HealStart":34,"HealDuration":0.6,"RefillDuration":0.7},"Outfit":[0,0,0,0,0,0]}
        """
    }

    private func expectAction(_ payload: String, on session: LocalSession) async throws {
        let event = try await wait(on: session) { $0.kind == "action" }
        XCTAssertEqual(event.payload, payload)
    }

    private func expectRejection(of message: String) async throws {
        let host = LocalSession()
        let roomName = "パラモン-" + String(UUID().uuidString.prefix(8))
        host.host(room: roomName, player: "ホスト")
        let endpoint = NWEndpoint.service(
            name: roomName, type: LocalSession.serviceType, domain: "local.", interface: nil
        )
        let connection = NWConnection(to: endpoint, using: .tcp)
        defer {
            connection.cancel()
            host.stop()
        }

        connection.start(queue: .global())
        send(message, to: connection)

        let failure = try await wait(on: host) { $0.state == "Failed" }
        XCTAssertEqual(failure.error, "対戦データの形式が違います。")
    }

    private func send(_ message: String, to connection: NWConnection) {
        let data = Data(message.utf8)
        var size = UInt32(data.count).bigEndian
        var frame = withUnsafeBytes(of: &size) { Data($0) }
        frame.append(data)
        connection.send(content: frame, completion: .idempotent)
    }

    private func findRoom(_ name: String, on session: LocalSession) async throws -> LocalSession.Room {
        let event = try await wait(on: session) { event in
            event.rooms?.contains(where: { $0.name == name }) == true
        }
        return try XCTUnwrap(event.rooms?.first(where: { $0.name == name }))
    }

    private func wait(
        on session: LocalSession, until matches: (LocalSession.Event) -> Bool
    ) async throws -> LocalSession.Event {
        let clock = ContinuousClock()
        let deadline = clock.now + .seconds(10)
        while clock.now < deadline {
            while let event = session.poll() {
                if matches(event) { return event }
                if event.state == "Failed" {
                    throw CommunicationError(event.error ?? "通信に失敗しました。")
                }
            }
            try await Task.sleep(for: .milliseconds(15))
        }
        throw CommunicationError("通信イベントが10秒以内に届きませんでした。")
    }

    private struct CommunicationError: Error, CustomStringConvertible {
        let description: String

        init(_ description: String) {
            self.description = description
        }
    }
}
