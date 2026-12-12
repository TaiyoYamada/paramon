using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private GUIStyle nameFieldStyle;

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
        bool editable =
            state == SessionState.Idle || state == SessionState.Failed || state == SessionState.Disconnected;

        Panel(R(28, 126, 479, 689));
        Text(R(53, 144, 428, 54), "ルームの［準備{じゅんび}］", 29, white, false, true);
        Text(R(53, 214, 428, 41), "ニックネーム", 24, white, false, true);
        Text(R(53, 323, 428, 41), "ルームの［名前{なまえ}］", 24, white, false, true);
        string nickname =
            NameField(R(53, 258, 429, 55), "nickname", editable ? playerName : player.Name, editable);
        string enteredRoomName = NameField(R(53, 367, 429, 55), "room",
                                           editable ? roomName : RubyText.ExternalName(roomName), editable);
        if (editable)
        {
            playerName = nickname;
            roomName = enteredRoomName;
        }
        Text(R(53, 431, 429, 39), "かな・ローマ［字{じ}］・［数字{すうじ}］", 20, muted);
        if (Button(R(53, 492, 429, 68), "ルームを［作{つく}］る", orange, 25, editable))
        {
            PersistPlayer();
            multiplayer.Host(RubyText.ExternalName(roomName), player.Name);
        }
        if (Button(R(53, 577, 429, 68), "ルームを［探{さが}］す", null, 25,
                   editable || state == SessionState.Browsing))
        {
            PersistPlayer();
            roomOffset = 0;
            multiplayer.Browse(player.Name);
        }
        if (editable)
            Text(R(53, 693, 429, 71), "［同{おな}］じWi-Fiにつないであそぼう。", 23, muted);
        else if (Button(R(53, 739, 429, 53), "ルームを［出{で}］る", null, 22))
        {
            multiplayer.Stop();
            peer = null;
            peerReady = false;
            previousSessionState = SessionState.Idle;
        }

        Panel(R(530, 126, 642, 689));
        string status;
        switch (state)
        {
        case SessionState.Hosting:
            status = "［参加者{さんかしゃ}］を［待{ま}］っています";
            break;
        case SessionState.Browsing:
            status = "［見{み}］つかったルーム";
            break;
        case SessionState.Connecting:
            status = "［接続中{せつぞくちゅう}］";
            break;
        case SessionState.Connected:
            status = "［参加者{さんかしゃ}］";
            break;
        case SessionState.Disconnected:
            status = "［接続{せつぞく}］が［切{き}］れました";
            break;
        case SessionState.Failed:
            status = "［接続{せつぞく}］できませんでした";
            break;
        default:
            status = "ルームに［参加{さんか}］する";
            break;
        }
        Text(R(558, 144, 586, 54), status, 29, white, false, true);

        if (state == SessionState.Connected || state == SessionState.Hosting)
        {
            bool connected = state == SessionState.Connected;
            LobbySeat(R(558, 226, 586, 112), "じぶん", player.Name, orange, player.Outfit);
            LobbySeat(R(558, 353, 586, 112), "［相手{あいて}］",
                      connected ? RubyText.ExternalName(multiplayer.PeerName)
                                : "［参加{さんか}］を［待{ま}］っています",
                      aqua, connected ? peer?.Outfit : null);
            if (!multiplayer.IsHost)
                Text(R(568, 530, 563, 135), "ホストがバトルを［始{はじ}］めるまで［待{ま}］ってね。", 25,
                     muted, true);
            else
            {
                if (state == SessionState.Hosting)
                    Text(
                        R(569, 490, 562, 122),
                        "［相手{あいて}］の［端末{たんまつ}］で「ルームを［探{さが}］す」を［選{えら}］んでね。",
                        24, muted, true);
                else if (!peerReady)
                    Text(R(569, 490, 562, 122),
                         "［相手{あいて}］の［準備{じゅんび}］を［待{ま}］っています。", 24, muted, true);
                if (Button(R(558, 705, 586, 78), "バトル［開始{かいし}］", orange, 28,
                           connected && peerReady))
                    multiplayer.StartMatch(Random.Range(1, 999999999), MatchProfileJson());
            }
        }
        else if (state == SessionState.Browsing)
        {
            var rooms = multiplayer.Rooms;
            roomOffset = Mathf.Min(roomOffset, (Mathf.Max(0, rooms.Count - 1) / 5) * 5);
            if (rooms.Count == 0)
            {
                LobbyWaiting(
                    R(558, 226, 586, 393), "ルームを［探{さが}］しています",
                    "［相手{あいて}］の［端末{たんまつ}］で「ルームを［作{つく}］る」を［選{えら}］んでね。");
            }
            for (int index = roomOffset; index < Mathf.Min(rooms.Count, roomOffset + 5); index++)
            {
                var room = rooms[index];
                if (Button(R(558, 221 + (index - roomOffset) * 94, 586, 75), RubyText.ExternalName(room.Name),
                           null, 25))
                    multiplayer.Join(room.Id);
            }
            if (rooms.Count > 5)
            {
                if (Button(R(558, 729, 188, 54), "〈", null, 24, roomOffset > 0))
                    roomOffset -= 5;
                Text(R(752, 729, 198, 54), $"{roomOffset / 5 + 1} / {(rooms.Count + 4) / 5}", 22, muted,
                     true);
                if (Button(R(956, 729, 188, 54), "〉", null, 24, roomOffset + 5 < rooms.Count))
                    roomOffset += 5;
            }
        }
        else if (state == SessionState.Failed || state == SessionState.Disconnected)
        {
            Text(R(566, 235, 570, 154),
                 "Wi-Fiと「ローカルネットワーク」の［許可{きょか}］を［確{たし}］かめてね。", 27, muted);
            if (Button(R(558, 705, 586, 78), "もう［一度{いちど}］つなぐ", orange, 27))
                multiplayer.Retry();
        }
        else if (state == SessionState.Connecting)
        {
            LobbyWaiting(R(558, 226, 586, 393), "ルームにつないでいます", "");
        }
        else if (state == SessionState.Idle)
        {
            Badge(R(714, 254, 274, 268), HomeIcon.Players);
            Text(
                R(562, 523, 578, 137),
                "ひとりがルームを［作{つく}］ってね。\nもうひとりがルームを［選{えら}］ぶと\nバトルができるよ。",
                27, white, true, true);
        }
    }

    private string NameField(Rect area, string control, string name, bool editable = true)
    {
        bool focused = editable && GUI.GetNameOfFocusedControl() == control;
        Color rim = focused ? aqua : editable ? new Color32(113, 133, 151, 255) : slate;
        Plate(R(area.x, area.y + 4, area.width, area.height), new Color32(7, 10, 18, 181), 13);
        Plate(area, rim, 13);
        Rect input = Inset(area, focused ? 2 : 1);
        Plate(input, new Color32(24, 34, 47, 255), 11);
        Plate(R(input.x + 7, input.y + 2, input.width - 14, 4), ink, 2);
        if (!editable)
        {
            Text(R(input.x + 16, input.y, input.width - 32, input.height), name, 20, muted);
            return name;
        }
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

    private void LobbySeat(Rect area, string label, string name, Color color, int[] outfit)
    {
        Plate(area, ink, 17);
        if (outfit != null)
            Head(R(area.x + 7, area.y + 5, 100, 100), outfit);
        else
            Badge(R(area.x + 18, area.y + 13, 81, 82), HomeIcon.Players);
        Text(R(area.x + 111, area.y + 10, area.width - 123, 40), label, 20, color, false, true);
        Text(R(area.x + 111, area.y + 52, area.width - 123, 45), name, 22, outfit != null ? white : muted);
    }

    private void LobbyWaiting(Rect area, string heading, string message)
    {
        Badge(R(area.center.x - 102, area.y + 5, 204, 183), HomeIcon.Players);
        Text(R(area.x + 12, area.y + 191, area.width - 24, 63), heading, 27, white, true, true);
        for (int index = 0; index < 3; index++)
        {
            float phase = Time.unscaledTime * 4 - index * 1.5f;
            Color color = Color.Lerp(ink, aqua, .65f + .35f * Mathf.Sin(phase));
            Plate(R(area.center.x - 23 + index * 18, area.y + 262, 10, 10), color, 5);
        }
        Text(R(area.x + 12, area.y + 295, area.width - 24, 90), message, 23, muted, true);
    }
}
}
