using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
    public sealed partial class ParamonGame
    {
        private void Multiplayer()
        {
            Panel(R(33, 127, 548, 698));
            Panel(R(601, 127, 566, 698));
            if (!multiplayer.IsSupported && !capture)
            {
                Text(R(69, 160, 477, 230), "この［端末{たんまつ}］ではルームを［使{つか}］えないよ。", 34, gold, false, true);
                Text(R(639, 168, 487, 166), "iPadどうしで、［同{おな}］じWi-Fiにつないであそぼう。", 30, white);
                return;
            }

            var state = multiplayer.State;
            bool editable = state == SessionState.Idle || state == SessionState.Failed || state == SessionState.Disconnected;
            Text(R(66, 146, 473, 63), "ルーム", 38, mint, false, true);
            Text(R(66, 210, 473, 52), "ニックネーム（かな・ローマ［字{じ}］）", 23);
            Text(R(66, 347, 473, 45), "ルームの［名前{なまえ}］", 23);
            if (editable)
            {
                var style = new GUIStyle(GUI.skin.textField)
                {
                    font = RubyText.Font,
                    fontSize = 27,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(14, 14, 0, 0)
                };
                playerName = RubyText.ExternalName(GUI.TextField(R(66, 268, 472, 55), playerName, 20, style), true);
                roomName = RubyText.ExternalName(GUI.TextField(R(66, 404, 472, 55), roomName, 20, style), true);
            }
            else
            {
                Text(R(66, 268, 472, 55), player.Name, 27);
                Text(R(66, 404, 472, 55), RubyText.ExternalName(roomName), 27);
            }
            if (Button(R(66, 486, 472, 67), "ルームを［作{つく}］る", mint, 29, editable))
            {
                PersistPlayer();
                multiplayer.Host(RubyText.ExternalName(roomName), player.Name);
            }
            if (Button(R(66, 570, 472, 67), "ルームを［探{さが}］す", null, 29, editable || state == SessionState.Browsing))
            {
                PersistPlayer();
                roomOffset = 0;
                multiplayer.Browse(player.Name);
            }
            Text(R(66, 652, 472, 90), "［同{おな}］じWi-Fiにつないであそぼう。", 23, muted);
            if (!editable && Button(R(66, 747, 472, 55), "ルームを［出{で}］る", null, 22))
            {
                multiplayer.Stop();
                peer = null;
                peerReady = false;
                previousSessionState = SessionState.Idle;
            }

            string status;
            switch (state)
            {
                case SessionState.Hosting: status = "［参加者{さんかしゃ}］を［待{ま}］っています"; break;
                case SessionState.Browsing: status = "［見{み}］つかったルーム"; break;
                case SessionState.Connecting: status = "［接続中{せつぞくちゅう}］"; break;
                case SessionState.Connected: status = "［参加者{さんかしゃ}］"; break;
                case SessionState.Disconnected: status = "［接続{せつぞく}］が［切{き}］れました"; break;
                case SessionState.Failed: status = "［接続{せつぞく}］できませんでした"; break;
                default: status = "ルームに［参加{さんか}］する"; break;
            }
            Text(R(637, 146, 495, 75), status, 32, mint, false, true);

            if (state == SessionState.Connected || state == SessionState.Hosting)
            {
                Text(R(640, 246, 490, 71), "じぶん ・ " + player.Name, 29);
                Text(R(640, 330, 490, 71), state == SessionState.Hosting ? "［待機中{たいきちゅう}］" :
                    "［相手{あいて}］ ・ " + RubyText.ExternalName(multiplayer.PeerName), 29);
                if (!multiplayer.IsHost)
                    Text(R(639, 507, 491, 100), "ホストの［開始{かいし}］を［待{ま}］ってね。", 27, muted);
                else if (Button(R(640, 690, 491, 100), "バトル［開始{かいし}］", gold, 31,
                    state == SessionState.Connected && peerReady))
                    multiplayer.StartMatch(Random.Range(1, 999999999), JsonUtility.ToJson(player));
                if (state == SessionState.Connected && !peerReady && multiplayer.IsHost)
                    Text(R(639, 507, 491, 100), "［相手{あいて}］の［準備{じゅんび}］を［待{ま}］っています。", 24, muted);
            }
            else if (state == SessionState.Browsing)
            {
                var rooms = multiplayer.Rooms;
                if (rooms.Count == 0)
                    Text(R(640, 242, 496, 125), "ルームを［検索中{けんさくちゅう}］。", 29, muted);
                roomOffset = Mathf.Min(roomOffset, (Mathf.Max(0, rooms.Count - 1) / 5) * 5);
                for (int index = roomOffset; index < Mathf.Min(rooms.Count, roomOffset + 5); index++)
                {
                    var room = rooms[index];
                    if (Button(R(640, 235 + (index - roomOffset) * 90, 489, 71),
                        RubyText.ExternalName(room.Name), mint, 26))
                        multiplayer.Join(room.Id);
                }
                if (Button(R(640, 736, 230, 55), "〈", null, 24, roomOffset > 0))
                    roomOffset -= 5;
                if (Button(R(900, 736, 230, 55), "〉", null, 24, roomOffset + 5 < rooms.Count))
                    roomOffset += 5;
            }
            else if (state == SessionState.Failed || state == SessionState.Disconnected)
            {
                Text(R(639, 243, 489, 154),
                    "Wi-Fiと「ローカルネットワーク」の［許可{きょか}］を［確{たし}］かめてね。", 28, white);
                if (Button(R(641, 470, 489, 79), "もう［一度{いちど}］つなぐ", gold, 28))
                    multiplayer.Retry();
            }
            else if (state == SessionState.Idle)
                Text(R(639, 245, 489, 155),
                    "ひとりがルームを［作{つく}］り、もうひとりがそのルームに［入{はい}］るとバトルできるよ。", 29);
        }
    }
}
