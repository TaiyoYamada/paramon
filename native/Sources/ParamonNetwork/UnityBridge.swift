//
//  UnityBridge.swift
//  ParamonNetwork
//  Created by 山田大陽 on 2026/12/12.
//

import Foundation

private func session(_ handle: UnsafeMutableRawPointer) -> LocalSession {
    Unmanaged<LocalSession>.fromOpaque(handle).takeUnretainedValue()
}

@_cdecl("paramon_local_create")
public func paramonLocalCreate() -> UnsafeMutableRawPointer {
    Unmanaged.passRetained(LocalSession()).toOpaque()
}

@_cdecl("paramon_local_destroy")
public func paramonLocalDestroy(_ handle: UnsafeMutableRawPointer) {
    Unmanaged<LocalSession>.fromOpaque(handle).takeRetainedValue().stop()
}

@_cdecl("paramon_local_host")
public func paramonLocalHost(
    _ handle: UnsafeMutableRawPointer, _ room: UnsafePointer<CChar>, _ player: UnsafePointer<CChar>
) {
    session(handle).host(room: String(cString: room), player: String(cString: player))
}

@_cdecl("paramon_local_browse")
public func paramonLocalBrowse(_ handle: UnsafeMutableRawPointer, _ player: UnsafePointer<CChar>) {
    session(handle).browse(player: String(cString: player))
}

@_cdecl("paramon_local_join")
public func paramonLocalJoin(_ handle: UnsafeMutableRawPointer, _ room: UnsafePointer<CChar>) {
    session(handle).join(roomID: String(cString: room))
}

@_cdecl("paramon_local_retry")
public func paramonLocalRetry(_ handle: UnsafeMutableRawPointer) {
    session(handle).retry()
}

@_cdecl("paramon_local_stop")
public func paramonLocalStop(_ handle: UnsafeMutableRawPointer) {
    session(handle).stop()
}

@_cdecl("paramon_local_start_match")
public func paramonLocalStartMatch(
    _ handle: UnsafeMutableRawPointer, _ seed: Int32, _ settings: UnsafePointer<CChar>
) {
    session(handle).startMatch(seed: seed, settings: String(cString: settings))
}

@_cdecl("paramon_local_send_action")
public func paramonLocalSendAction(_ handle: UnsafeMutableRawPointer, _ action: UnsafePointer<CChar>) {
    session(handle).sendAction(String(cString: action))
}

@_cdecl("paramon_local_poll")
public func paramonLocalPoll(_ handle: UnsafeMutableRawPointer) -> UnsafeMutablePointer<CChar>? {
    guard let event = session(handle).poll(),
          let data = try? JSONEncoder().encode(event),
          let json = String(data: data, encoding: .utf8) else { return nil }
    return strdup(json)
}

@_cdecl("paramon_local_free")
public func paramonLocalFree(_ json: UnsafeMutablePointer<CChar>) {
    free(json)
}
