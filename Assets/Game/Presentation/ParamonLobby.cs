using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private GUIStyle nameFieldStyle;
    private bool lobbyNameSuggested;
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
            Text(R(270, 403, 660, 105), "この［端末{たんまつ}］ではルームを［使{つか}］えないよ。", 32, white,
                 true, true);
            Text(R(295, 521, 610, 106), "iPadどうしで、［同{おな}］じWi-Fiにつないであそぼう。", 26, muted,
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
            LobbyRooms();
            LobbyExit();
            break;
        default:
            LobbyPair(state);
            LobbyExit();
            break;
        }
    }

    private void LobbySetup(SessionState state)
    {
        if (!lobbyNameSuggested)
        {
            // 同じ教室のルームを見分けやすくする。
            int number = capture ? 2027 : 1000 + (System.Guid.NewGuid().GetHashCode() & int.MaxValue) % 9000;
            roomName = $"ルーム{number}";
            lobbyNameSuggested = true;
        }

        Panel(R(28, 126, 1144, 198));
        if (state == SessionState.Idle)
        {
            Badge(R(47, 139, 149, 163), HomeIcon.Players);
            Text(R(217, 151, 449, 62), "ふたりでペアになろう", 34, white, false, true);
            Text(R(217, 219, 449, 67), "［同{おな}］じWi-Fiにつないでね。", 24, muted);
        }
        else
        {
            string status = state == SessionState.Failed
                                ? "つなげなかったよ"
                                : "［相手{あいて}］との［接続{せつぞく}］が［切{き}］れたよ";
            Text(R(54, 139, 614, 50), status, 28, coral, false, true);
            Text(R(54, 191, 614, 45), "Wi-Fiとローカルネットワークの［許可{きょか}］を［確{たし}］かめてね。",
                 22, muted);
        }

        Text(R(698, 146, 438, 45), "じぶんのニックネーム", 24, white, false, true);
        playerName = NameField(R(698, 194, 438, 54), "nickname", playerName);
        Text(R(698, 249, 438, 49), "かな・ローマ［字{じ}］・［数字{すうじ}］", 20, muted);

        Panel(R(28, 350, 556, 451));
        Plate(R(53, 387, 6, 47), orange, 3);
        Text(R(75, 368, 477, 76), "ルームを［作{つく}］る［人{ひと}］", 35, white, false, true);
        Text(R(54, 459, 504, 58), "ペアのどちらかひとりが［作{つく}］るよ。", 24, muted);
        Text(R(54, 558, 504, 40), "ルームの［名前{なまえ}］", 24, white, false, true);
        roomName = NameField(R(54, 604, 504, 54), "room", roomName);
        if (Button(R(54, 690, 504, 84), "ルームを［作{つく}］る", orange, 30))
        {
            PersistPlayer();
            lobbyRecordAtEntry = latest;
            lobbyNamesAtEntry = (playerName, roomName);
            activeRoomName = RubyText.ExternalName(roomName);
            multiplayer.Host(activeRoomName, player.Name);
        }

        Panel(R(616, 350, 556, 451));
        Plate(R(642, 387, 6, 47), aqua, 3);
        Text(R(664, 368, 477, 76), "ルームに［参加{さんか}］する［人{ひと}］", 35, white, false, true);
        Text(R(642, 459, 504, 76),
             "［相手{あいて}］がルームを［作{つく}］ったら\n「ルームを［探{さが}］す」をおしてね。", 24,
             muted);
        Plate(R(642, 566, 504, 92), Color.Lerp(ink, aqua, .13f), 14);
        Text(R(660, 572, 468, 79),
             "［相手{あいて}］の［画面{がめん}］と\nおなじ［名前{なまえ}］を［選{えら}］ぼう。", 24, white,
             true, true);
        if (Button(R(642, 690, 504, 84), "ルームを［探{さが}］す", aqua, 30))
            BrowseLobby();

        if (state != SessionState.Idle)
        {
            bool canRetry = lobbyNamesAtEntry == (playerName, roomName);
            if (!canRetry)
                Text(R(420, 239, 250, 66), "［作{つく}］るか［探{さが}］すを\n［選{えら}］んでね。", 20,
                     white);
            if (Button(R(54, 242, 351, 62), "もう［一度{いちど}］つなぐ", orange, 24, canRetry))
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

    private void LobbyRooms()
    {
        Panel(R(28, 126, 352, 564));
        Text(R(54, 149, 300, 56), "［参加{さんか}］する［人{ひと}］", 30, white, true, true);
        Head(R(90, 216, 228, 218), player.Outfit);
        Text(R(54, 426, 300, 54), player.Name, 26, white, true, true);
        Text(R(54, 488, 300, 83),
             "［相手{あいて}］の［画面{がめん}］と\nおなじ［名前{なまえ}］を［選{えら}］んでね。", 22, muted,
             true);
        if (Button(R(55, 601, 298, 63), "もう［一度{いちど}］［探{さが}］す", null, 22))
            BrowseLobby();

        Panel(R(406, 126, 766, 675));
        var rooms = multiplayer.Rooms;
        Text(R(434, 145, 526, 58), "ルームを［選{えら}］ぶ", 32, white, false, true);
        Text(R(982, 152, 161, 45), $"{rooms.Count}ルーム", 22, aqua, true, true);
        roomOffset = Mathf.Min(roomOffset, (Mathf.Max(0, rooms.Count - 1) / 5) * 5);
        if (rooms.Count == 0)
        {
            Badge(R(688, 240, 202, 180), HomeIcon.Players);
            LobbySignal(R(603, 427, 540, 65), "ルームを［探{さが}］しています", aqua, true);
            Text(R(446, 518, 686, 79),
                 "［相手{あいて}］の［端末{たんまつ}］で「ルームを［作{つく}］る」をおしてもらおう。", 25,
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
            Text(R(content.x + 21, content.y, content.width - 162, content.height),
                 RubyText.ExternalName(room.Name), 26, white, false, true);
            Text(R(content.xMax - 133, content.y, 115, content.height), "［参加{さんか}］ 〉", 23, aqua, true,
                 true);
        }
        if (released)
            pressedLobbyRoomId = null;
        if (lobbyRoomChanged || !string.IsNullOrEmpty(multiplayer.Error))
            Text(R(444, 642, 688, 58),
                 "ルームの［一覧{いちらん}］が［変{か}］わったよ。もう［一度{いちど}］［選{えら}］んでね。",
                 23, coral, true, true);
        if (rooms.Count > 5)
        {
            if (Button(R(434, 713, 202, 59), "〈 ［前{まえ}］へ", null, 22, roomOffset > 0))
                roomOffset -= 5;
            Text(R(643, 713, 290, 59), $"{roomOffset / 5 + 1} / {(rooms.Count + 4) / 5}", 22, muted, true);
            if (Button(R(940, 713, 202, 59), "［次{つぎ}］へ 〉", null, 22, roomOffset + 5 < rooms.Count))
                roomOffset += 5;
        }
    }

    private void LobbyPair(SessionState state)
    {
        bool host = multiplayer.IsHost;
        bool connected = state == SessionState.Connected;
        bool canStart = host && connected && peerReady;
        bool rematch =
            connected && saved && latest != null && latest.Multiplayer && latest != lobbyRecordAtEntry;
        Panel(R(28, 126, 1144, 122));
        Text(R(53, 143, 696, 36), "ルームの［名前{なまえ}］", 20, muted, false, true);
        Text(R(53, 178, 696, 53), activeRoomName, 35, white, false, true);
        Text(R(773, 152, 369, 71),
             host ? "この［端末{たんまつ}］がルームを［作{つく}］ったよ"
                  : "［参加{さんか}］する［人{ひと}］の［端末{たんまつ}］",
             22, host ? orange : aqua, true, true);

        LobbySeat(R(28, 269, 556, 319), "じぶん", player.Name, orange, player.Outfit);
        string partnerName = connected ? RubyText.ExternalName(multiplayer.PeerName)
                             : host    ? "［参加{さんか}］を［待{ま}］っています"
                                       : "［接続中{せつぞくちゅう}］";
        LobbySeat(R(616, 269, 556, 319), "［相手{あいて}］", partnerName, aqua,
                  connected ? peer?.Outfit : null);

        Panel(R(28, 608, 1144, 193));
        string status;
        string instruction;
        if (state == SessionState.Hosting)
        {
            status = "［相手{あいて}］を［待{ま}］っています";
            instruction = "［相手{あいて}］の［端末{たんまつ}］で「ルームを［探{さが}］す」をおしてね。";
        }
        else if (state == SessionState.Connecting)
        {
            status = "ルームにつないでいます";
            instruction = "つながるまで、そのまま［待{ま}］ってね。";
        }
        else if (canStart)
        {
            status = rematch ? "もう［一度{いちど}］バトルできるよ" : "ふたりの［準備{じゅんび}］ができたよ";
            instruction = "この［端末{たんまつ}］でバトルを［始{はじ}］めよう。";
        }
        else if (host)
        {
            status = "［相手{あいて}］の［準備{じゅんび}］を［待{ま}］っています";
            instruction =
                rematch
                    ? "［相手{あいて}］が［結果{けっか}］からルームへもどると、もう［一度{いちど}］バトルできるよ。"
                    : "［準備{じゅんび}］ができると、バトルを［始{はじ}］められるよ。";
        }
        else
        {
            status = "つながったよ";
            instruction = "ルームを［作{つく}］った［人{ひと}］がバトルを［始{はじ}］めるよ。";
        }

        LobbySignal(R(53, 626, 750, 53), status, canStart ? orange : aqua, !connected || host && !peerReady);
        Text(R(77, 682, 705, 78), instruction, 23, muted);
        if (rematch)
        {
            Plate(R(809, 627, 333, 47), ink, 12);
            Text(R(822, 629, 164, 43), "さっきの［結果{けっか}］", 20, muted);
            Text(R(979, 629, 150, 43), Outcome(latest.Outcome), 23, OutcomeColor(latest.Outcome), true, true);
        }
        if (host &&
            Button(R(809, 687, 333, 83), rematch ? "もう［一度{いちど}］バトル" : "バトルを［始{はじ}］める",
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
        if (Button(R(934, 34, 238, 64), "ルームを［出{で}］る", null, 22))
        {
            multiplayer.Stop();
            peer = null;
            peerReady = false;
            previousSessionState = SessionState.Idle;
        }
    }

    private string NameField(Rect area, string control, string name)
    {
        bool focused = GUI.GetNameOfFocusedControl() == control;
        Color rim = focused ? aqua : new Color32(113, 133, 151, 255);
        Plate(R(area.x, area.y + 4, area.width, area.height), new Color32(7, 10, 18, 181), 13);
        Plate(area, rim, 13);
        Rect input = Inset(area, focused ? 2 : 1);
        Plate(input, new Color32(24, 34, 47, 255), 11);
        Plate(R(input.x + 7, input.y + 2, input.width - 14, 4), ink, 2);
        if (nameFieldStyle == null)
        {
            nameFieldStyle = new GUIStyle(
                GUIStyle.none) { font = RubyText.Font, fontSize = 20, alignment = TextAnchor.MiddleLeft,
                                 clipping = TextClipping.Clip, padding = new RectOffset(16, 16, 0, 0) };
            nameFieldStyle.normal.textColor = white;
            nameFieldStyle.focused.textColor = white;
            nameFieldStyle.hover.textColor = white;
            nameFieldStyle.active.textColor = white;
        }
        GUI.SetNextControlName(control);
        return RubyText.ExternalName(GUI.TextField(input, name, 20, nameFieldStyle), true);
    }
}
}
