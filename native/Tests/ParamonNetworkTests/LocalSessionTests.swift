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

        guest.sendAction("{\"設定\":\"青\"}")
        let profile = try await wait(on: host) { $0.kind == "action" }
        XCTAssertEqual(profile.payload, "{\"設定\":\"青\"}")

        let settings = "{\"地形\":\"草原\"}"
        host.startMatch(seed: -2026, settings: settings)
        let hostMatch = try await wait(on: host) { $0.kind == "match" }
        let guestMatch = try await wait(on: guest) { $0.kind == "match" }
        XCTAssertEqual(hostMatch.seed, -2026)
        XCTAssertEqual(guestMatch.seed, hostMatch.seed)
        XCTAssertEqual(hostMatch.payload, settings)
        XCTAssertEqual(guestMatch.payload, hostMatch.payload)

        host.sendAction("{\"行動\":\"交代\"}")
        let turn = try await wait(on: guest) { $0.kind == "action" }
        XCTAssertEqual(turn.payload, "{\"行動\":\"交代\"}")

        host.startMatch(seed: 2026, settings: settings)
        let rematch = try await wait(on: guest) { $0.kind == "match" }
        XCTAssertEqual(rematch.seed, 2026)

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

    func testIncompatibleHelloClosesConnection() async throws {
        try await expectRejection(of: #"{"kind":"hello","version":1,"name":"ゲスト"}"#)
    }

    func testMatchBeforeHelloClosesConnection() async throws {
        try await expectRejection(of: #"{"kind":"match","seed":42}"#)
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

        let data = Data(message.utf8)
        var size = UInt32(data.count).bigEndian
        var frame = withUnsafeBytes(of: &size) { Data($0) }
        frame.append(data)
        connection.start(queue: .global())
        connection.send(content: frame, completion: .idempotent)

        let failure = try await wait(on: host) { $0.state == "Failed" }
        XCTAssertEqual(failure.error, "対戦データの形式が違います。")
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
