using System.Collections.Generic;
using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private bool lobbyNameSuggested;
    private int suggestedNumber;
    private string activeRoomName;
    private Record lobbyRecordAtEntry;
    private (string Player, string Room) lobbyNamesAtEntry;
    private string pressedLobbyRoomId;
    private int pressedLobbyRoomRow;
    private bool lobbyRoomChanged;

    private void Multiplayer()
    {
        if (!multiplayer.IsSupported && !capture)
        {
            Panel(R(238, 172, 724, 565));
            Badge(R(503, 198, 194, 194), HomeIcon.Players);
            Text(R(270, 403, 660, 105), L.T("lobby.rooms_are_unavailable_on_this"), 32, white,
                 true, true);
            Text(R(295, 521, 610, 106), L.T("lobby.connect_both_ipads_to_the"), 26, muted,
                 true);
            return;
        }

        if (roomPicture != null)
        {
            roomPicture();
            Text(R(510, 34, 386, 57), L.T("lobby.preview_offline"), 21, gold, true,
                 true);
            return;
        }

        var state = multiplayer.State;
        switch (state)
        {
        case SessionState.Idle:
        case SessionState.Failed:
        case SessionState.Disconnected:
            LobbySetup(state);
            break;
        case SessionState.Browsing:
            LobbyRooms(multiplayer.Rooms);
            LobbyExit();
            break;
        default:
            LobbyPair(state, multiplayer.IsHost, multiplayer.PeerName);
            LobbyExit();
            break;
        }
    }

    private void LobbySetup(SessionState state)
    {
        if (!lobbyNameSuggested)
        {
            // 同じ教室のルームを見分けやすくする。
            suggestedNumber = capture ? 2027 : 1000 + (System.Guid.NewGuid().GetHashCode() & int.MaxValue) % 9000;
            roomName = L.F("lobby.room", suggestedNumber);
            lobbyNameSuggested = true;
        }

        Panel(R(28, 126, 1144, 198));
        if (state == SessionState.Idle)
        {
            Badge(R(47, 139, 149, 163), HomeIcon.Players);
            Text(R(217, 151, 449, 62), L.T("lobby.play_with_a_friend"), 34, white, false, true);
            Text(R(217, 217, 449, 72),
                 L.T("lobby.join_the_same_wi_fi"), 22, muted);
        }
        else
        {
            string status = state == SessionState.Failed
                                ? L.T("lobby.couldn_t_connect")
                                : L.T("lobby.connection_lost");
            Text(R(54, 139, 614, 50), status, 28, coral, false, true);
            Text(R(54, 191, 614, 45), L.T("lobby.check_wi_fi_and_allow"),
                 22, muted);
        }

        Text(R(698, 140, 438, 40), L.T("lobby.your_nickname"), 24, white, false, true);
        playerName = NameField(R(698, 182, 438, 54), "nickname", playerName);
        Text(
            R(698, 237, 438, 65),
            L.T("lobby.pick_a_nickname_not_your"),
            20, muted);

        Panel(R(28, 350, 556, 451));
        Plate(R(54, 374, 504, 156), Color.Lerp(ink, orange, .17f), 18, graphite);
        WorkshopIcon(R(57, 376, 152, 152), 0);
        Text(R(221, 390, 320, 61), L.T("lobby.host"), 30, orange, false, true);
        Text(R(221, 442, 320, 77),
             L.T("lobby.tell_your_friend_your_room"), 22, white);
        Text(R(54, 546, 504, 49), L.T("lobby.room_name"), 24, white, false, true);
        roomName = NameField(R(54, 603, 504, 55), "room", roomName);
        if (Button(R(54, 690, 504, 84), L.T("lobby.create_room"), orange, 30))
        {
            PersistPlayer();
            lobbyRecordAtEntry = latest;
            lobbyNamesAtEntry = (playerName, roomName);
            activeRoomName = RubyText.ExternalName(roomName);
            multiplayer.Host(activeRoomName, player.Name);
        }

        Panel(R(616, 350, 556, 451));
        Plate(R(642, 374, 504, 156), Color.Lerp(ink, aqua, .17f), 18, graphite);
        WorkshopIcon(R(645, 376, 152, 152), 1);
        Text(R(809, 390, 320, 61), L.T("lobby.join"), 30, aqua, false, true);
        Text(R(809, 442, 320, 77), L.T("lobby.once_your_friend_makes_a"), 22,
             white);
        Plate(R(642, 547, 504, 111), Color.Lerp(ink, aqua, .10f), 14, graphite);
        Text(
            R(664, 558, 460, 89),
            L.T("lobby.ask_for_the_room_name"),
            24, white, true, true);
        if (Button(R(642, 690, 504, 84), L.T("lobby.find_room"), aqua, 30))
            BrowseLobby();

        if (state != SessionState.Idle)
        {
            bool canRetry = lobbyNamesAtEntry == (playerName, roomName);
            if (!canRetry)
                Text(R(420, 239, 250, 66), L.T("lobby.create_a_room_or_find"), 20,
                     white);
            if (Button(R(54, 242, 351, 62), L.T("lobby.try_again"), orange, 24, canRetry))
            {
                lobbyRecordAtEntry = latest;
                pressedLobbyRoomId = null;
                lobbyRoomChanged = false;
                multiplayer.Retry();
            }
        }
    }

    private void BrowseLobby()
    {
        PersistPlayer();
        lobbyRecordAtEntry = latest;
        lobbyNamesAtEntry = (playerName, roomName);
        roomOffset = 0;
        pressedLobbyRoomId = null;
        lobbyRoomChanged = false;
        multiplayer.Browse(player.Name);
    }

    private void LobbyRooms(IReadOnlyList<Room> rooms)
    {
        Panel(R(28, 126, 352, 675));
        Plate(R(54, 152, 300, 272), Color.Lerp(ink, aqua, .17f), 18, graphite);
        WorkshopIcon(R(105, 168, 198, 198), 1);
        Text(R(62, 358, 284, 56), L.T("lobby.join"), 27, aqua, true, true);
        Head(R(60, 443, 87, 83), player.Outfit);
        Text(R(153, 461, 201, 49), L.T("lobby.your_nickname"), 18, muted);
        Text(R(55, 524, 300, 53), player.Name, 25, white, true, true);
        Text(
            R(55, 590, 300, 88),
            L.T("lobby.ask_for_room"),
            22, white, true);
        if (Button(R(55, 713, 298, 59), L.T("lobby.search_again"), aqua, 22))
            BrowseLobby();

        Panel(R(406, 126, 766, 675));
        Text(R(434, 145, 526, 58), L.T("lobby.pick_a_room"), 32, white, false, true);
        Text(R(982, 152, 161, 45), L.F("lobby.found", rooms.Count), 22, aqua, true, true);
        roomOffset = Mathf.Min(roomOffset, (Mathf.Max(0, rooms.Count - 1) / 5) * 5);
        if (rooms.Count == 0)
        {
            Plate(R(434, 230, 708, 401), Color.Lerp(ink, aqua, .10f), 18, graphite);
            WorkshopIcon(R(690, 247, 198, 198), 0);
            LobbySignal(R(607, 446, 532, 62), L.T("lobby.looking_for_rooms"), aqua, true);
            Text(R(454, 513, 668, 95),
                 L.T("lobby.ask_your_friend_to_tap"), 25,
                 muted, true);
        }

        var inputEvent = Event.current;
        bool released = inputEvent.type == EventType.MouseUp;
        for (int slot = 0; slot < 5; slot++)
        {
            int index = roomOffset + slot;
            var room = index < rooms.Count ? rooms[index] : null;
            Rect row = R(434, 230 + slot * 82, 708, 73);
            if (room != null && inputEvent.type == EventType.MouseDown &&
                row.Contains(inputEvent.mousePosition))
            {
                pressedLobbyRoomId = room.Id;
                pressedLobbyRoomRow = slot;
            }
            // 押している行が消えても、離すまではその行までの操作を残す。
            if (room == null && (pressedLobbyRoomId == null || slot > pressedLobbyRoomRow))
                break;
            bool join = Press(row);
            if (join)
            {
                lobbyRoomChanged = room == null || room.Id != pressedLobbyRoomId;
                if (!lobbyRoomChanged)
                {
                    lobbyRecordAtEntry = latest;
                    activeRoomName = RubyText.ExternalName(room.Name);
                    multiplayer.Join(room.Id);
                }
            }
            if (room == null)
                continue;
            Rect content = Key(row, slate, Down(row));
            WorkshopIcon(R(content.x + 15, content.center.y - 28, 56, 56), 0);
            Text(R(content.x + 83, content.y, content.width - 222, content.height),
                 RubyText.ExternalName(room.Name), 28, white, false, true);
            Text(R(content.xMax - 133, content.y, 115, content.height), L.T("lobby.join_arrow"), 23, aqua, true,
                 true);
        }
        if (released)
            pressedLobbyRoomId = null;
        if (lobbyRoomChanged || !string.IsNullOrEmpty(multiplayer.Error))
            Text(R(444, 642, 688, 58),
                 L.T("lobby.the_room_list_changed_pick"),
                 23, coral, true, true);
        if (rooms.Count > 5)
        {
            if (Button(R(434, 713, 202, 59), L.T("lobby.back"), null, 22, roomOffset > 0))
                roomOffset -= 5;
            Text(R(643, 713, 290, 59), $"{roomOffset / 5 + 1} / {(rooms.Count + 4) / 5}", 22, muted, true);
            if (Button(R(940, 713, 202, 59), L.T("lobby.next"), null, 22, roomOffset + 5 < rooms.Count))
                roomOffset += 5;
        }
    }

    private void LobbyPair(SessionState state, bool host, string peerName)
    {
        bool connected = state == SessionState.Connected;
        bool canStart = host && connected && peerReady;
        bool rematch =
            connected && saved && latest != null && latest.Multiplayer && latest != lobbyRecordAtEntry;
        Color roleColor = host ? orange : aqua;
        Panel(R(28, 126, 1144, 122));
        Plate(R(53, 143, 692, 88), white, 12, graphite);
        Text(R(72, 148, 653, 34), L.T("lobby.room_name"), 19, slate, false, true);
        Text(R(72, 176, 653, 50), activeRoomName, 34, ink, false, true);
        Plate(R(769, 143, 376, 88), Color.Lerp(ink, roleColor, .18f), 14, graphite);
        WorkshopIcon(R(776, 144, 86, 86), host ? 0 : 1);
        Text(R(874, 145, 254, 84),
             host ? L.T("lobby.host") : L.T("lobby.join"), 25,
             roleColor, false, true);

        LobbySeat(R(28, 269, 556, 319), L.T("lobby.you"), player.Name, orange, player.Outfit);
        string partnerName = connected ? RubyText.ExternalName(peerName)
                             : host    ? L.T("lobby.waiting_for_a_player")
                                       : L.T("lobby.connecting");
        LobbySeat(R(616, 269, 556, 319), L.T("batch.opponent"), partnerName, aqua,
                  connected ? peer?.Outfit : null);

        Panel(R(28, 608, 1144, 193));
        string status;
        string instruction;
        if (state == SessionState.Hosting)
        {
            status = L.T("lobby.waiting_for_your_friend");
            instruction =
                L.T("lobby.share_room");
        }
        else if (state == SessionState.Connecting)
        {
            status = L.T("lobby.joining_room");
            instruction = L.T("lobby.hang_on_while_we_connect");
        }
        else if (canStart)
        {
            status = rematch ? L.T("lobby.ready_for_a_rematch") : L.T("lobby.both_players_ready");
            instruction = L.T("lobby.start_the_battle_on_this");
        }
        else if (host)
        {
            status = L.T("lobby.waiting_for_your_friend_to");
            instruction =
                rematch
                    ? L.T("lobby.you_can_play_again_when")
                    : L.T("lobby.the_host_can_start_when");
        }
        else
        {
            status = L.T("lobby.connected");
            instruction = L.T("lobby.the_host_starts_the_battle");
        }

        LobbySignal(R(53, 626, 750, 53), status, roleColor, !connected || host && !peerReady);
        Text(R(77, 682, 705, 78), instruction, 23, muted);
        if (rematch)
        {
            Plate(R(809, 627, 333, 47), ink, 12);
            Text(R(822, 629, 164, 43), L.T("lobby.last_result"), 20, muted);
            Text(R(979, 629, 150, 43), Outcome(latest.Outcome), 23, OutcomeColor(latest.Outcome), true, true);
        }
        if (host &&
            Button(R(809, 687, 333, 83), rematch ? L.T("lobby.rematch") : L.T("lobby.start_battle"),
                   orange, 27, canStart))
            multiplayer.StartMatch(Random.Range(1, 999999999), MatchProfileJson());
    }

    private void LobbySeat(Rect area, string label, string name, Color color, int[] outfit)
    {
        Panel(area);
        Plate(R(area.x + 25, area.y + 76, area.width - 50, 149), Color.Lerp(ink, color, .21f), 20, graphite);
        Rect portrait = R(area.center.x - 110, area.y + 37, 220, 213);
        if (outfit != null)
            Head(portrait, outfit);
        else
            Badge(Inset(portrait, 28), HomeIcon.Players);
        Plate(R(area.x + 25, area.y + 27, 5, 37), color, 3);
        Text(R(area.x + 43, area.y + 22, area.width - 68, 46), label, 25, color, false, true);
        Text(R(area.x + 25, area.y + 246, area.width - 50, 56), name, 28, outfit != null ? white : muted,
             true, true);
    }

    private void LobbySignal(Rect area, string status, Color color, bool waiting)
    {
        float intensity = waiting ? .68f + .32f * Mathf.Sin(Time.unscaledTime * 4) : 1;
        Plate(R(area.x + 4, area.center.y - 5, 10, 10), Color.Lerp(ink, color, intensity), 5);
        Text(R(area.x + 24, area.y, area.width - 24, area.height), status, 27, white, false, true);
    }

    private void LobbyExit()
    {
        if (Button(R(934, 34, 238, 64), L.T("lobby.leave_room"), null, 22))
        {
            multiplayer.Stop();
            peer = null;
            peerReady = false;
            previousSessionState = SessionState.Idle;
        }
    }
}
}
