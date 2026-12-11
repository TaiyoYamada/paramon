using System;
using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
    public sealed partial class ParamonGame
    {
        private const float Width = 1200;
        private const float Height = 850;

        private void OnGUI()
        {
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / Width, safe.height / Height);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x + (safe.width - Width * scale) / 2,
                Screen.height - safe.yMax + (safe.height - Height * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));

            if (page == Page.Home)
                Home();
            else
            {
                Header();
                switch (page)
                {
                    case Page.Dress: Dress(); break;
                    case Page.Settings: Settings(); break;
                    case Page.Enemies: Enemies(); break;
                    case Page.Battle: Battle(); break;
                    case Page.Result: Result(); break;
                    case Page.History: History(); break;
                    case Page.Multiplayer: Multiplayer(); break;
                }
            }

            float fade = 1 - Mathf.Clamp01((Time.unscaledTime - entered) / .19f);
            if (fade > 0)
                Fill(new Rect(0, 0, Width, Height), new Color(ink.r, ink.g, ink.b, .60f * fade));
            GUI.matrix = previous;
        }

        private static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);

        private static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void Text(Rect rect, string value, int size = 28, Color? color = null, bool center = false, bool bold = false) =>
            RubyText.Draw(rect, value, size, color ?? white, center, bold);

        private void Panel(Rect rect)
        {
            Fill(R(rect.x + 5, rect.y + 8, rect.width, rect.height), new Color(0.02f, .03f, .14f, .65f));
            Fill(rect, new Color(.08f, .12f, .29f, .97f));
            Fill(R(rect.x, rect.y, rect.width, 3), new Color(.42f, .54f, .88f, .7f));
        }

        private bool Button(Rect rect, string label, Color? color = null, int size = 26, bool enabled = true, HomeIcon? symbol = null)
        {
            Color face = enabled ? color ?? blue : new Color32(53, 64, 103, 255);
            Rect inside = R(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 8);
            Fill(R(rect.x + 3, rect.y + 9, rect.width, rect.height + 2), new Color(.02f, .03f, .14f, .8f));
            Fill(rect, ink);
            Fill(inside, face);
            Fill(R(inside.x, inside.y, inside.width, 3), Color.Lerp(face, white, .55f));
            Fill(R(inside.x, inside.yMax - 5, inside.width, 5), Color.Lerp(face, ink, .4f));
            Color foreground = enabled && color.HasValue ? ink : white;
            if (symbol.HasValue)
            {
                float iconSize = rect.height > 100 ? 48 : 33;
                var icon = R(inside.x + 13, inside.center.y - iconSize / 2, iconSize, iconSize);
                DrawIcon(icon, symbol.Value, foreground);
                inside.xMin = icon.xMax + 6;
            }
            Text(inside, label, size, foreground, true, true);
            if (!enabled || !GUI.Button(rect, GUIContent.none, GUIStyle.none))
                return false;
            meter.PlayOneShot(click);
            return true;
        }

        private void Header()
        {
            string title;
            switch (page)
            {
                case Page.Dress: title = "きせかえ"; break;
                case Page.Settings: title = "バトルの［設定{せってい}］"; break;
                case Page.Enemies: title = "［相手{あいて}］を［選{えら}］ぶ"; break;
                case Page.Battle: title = networkBattle ? "みんなでバトル" : "ひとりでバトル"; break;
                case Page.Result: title = "バトルの［結果{けっか}］"; break;
                case Page.History: title = "バトルノート"; break;
                default: title = "みんなでバトル"; break;
            }

            Fill(R(28, 24, 1144, 80), ink);
            Fill(R(218, 39, 6, 45), mint);
            Text(R(242, 26, 760, 70), title, 40, white, false, true);
            if (page != Page.Battle && Button(R(42, 34, 148, 59), "〈 もどる", null, 23))
            {
                if (page == Page.Multiplayer)
                    LeaveMultiplayer();
                else if (page == Page.Result)
                    Go(networkBattle ? Page.Multiplayer : Page.Enemies);
                else if (page == Page.History)
                    Go(returnFromHistory);
                else
                    Go(Page.Home);
            }
        }

        private void Home()
        {
            Wordmark();
            if (Button(R(34, 685, 262, 74), "きせかえ", mint, symbol: HomeIcon.Style))
                Go(Page.Dress);
            if (Button(R(34, 773, 262, 62), "バトルノート", size: 23, symbol: HomeIcon.Notebook))
                Go(Page.History);
            if (Button(R(319, 773, 270, 62), "バトルの［設定{せってい}］", size: 23, symbol: HomeIcon.Settings))
                Go(Page.Settings);
            if (Button(R(612, 773, 270, 62), "みんなでバトル", pink, 23, symbol: HomeIcon.Players))
                OpenMultiplayer();
            if (Button(R(903, 682, 262, 153), "ひとりで\nバトル", gold, 32, symbol: HomeIcon.Battle))
                Go(Page.Enemies);
        }

        private void Dress()
        {
            Panel(R(32, 202, 309, 539));
            Panel(R(859, 202, 309, 539));
            Text(R(52, 214, 269, 67), "ボディの［色{いろ}］", 31, mint, true, true);
            Text(R(879, 214, 269, 67), "アクセサリー", 31, mint, true, true);
            for (int index = 0; index < GameCopy.Colors.Length; index++)
            {
                string label = (player.Color == index ? "● " : "") + GameCopy.Colors[index];
                if (Button(R(53, 300 + index * 77, 267, 61), label, palette[index]))
                {
                    player.Color = index;
                    PersistPlayer();
                    Stage.Show(0, -1, player.Color, 0, player.Accessory);
                }
            }
            for (int index = 0; index < GameCopy.Accessories.Length; index++)
            {
                string label = (player.Accessory == index ? "● " : "") + GameCopy.Accessories[index];
                if (Button(R(880, 300 + index * 77, 267, 61), label, player.Accessory == index ? mint : null))
                {
                    player.Accessory = index;
                    PersistPlayer();
                    Stage.Show(0, -1, player.Color, 0, player.Accessory);
                }
            }
        }

        private void Settings()
        {
            Panel(R(30, 126, 482, 700));
            Panel(R(533, 126, 637, 700));
            for (int index = 0; index < GameCopy.Settings.Length; index++)
            {
                var item = GameCopy.Settings[index];
                float y = 148 + index * 66;
                bool selected = setting == index;
                if (Button(R(49, y, 302, 54), item.Name, selected ? mint : null, 23))
                {
                    setting = index;
                    expanded = false;
                }
                Text(R(358, y, 134, 54), item.Format(item.Get(player.Settings)), 25,
                    selected ? mint : white, true, true);
            }

            var current = GameCopy.Settings[setting];
            Text(R(574, 152, 555, 79), current.Name, 44, mint, false, true);
            Text(R(574, 236, 555, 93), current.Short, 26);
            float before = current.Get(player.Settings);
            Text(R(574, 340, 555, 72), current.Format(before), 43, gold, true, true);
            Rect track = R(614, 426, 470, 54);
            Fill(R(track.x, track.center.y - 5, track.width, 10), ink);
            float position = Mathf.InverseLerp(current.Min, current.Max, before);
            Fill(R(track.x, track.center.y - 5, track.width * position, 10), mint);
            Fill(R(track.x + position * track.width - 13, track.center.y - 16, 26, 32), gold);
            float after = GUI.HorizontalSlider(track, before, current.Min, current.Max, GUIStyle.none, GUIStyle.none);
            if (!Mathf.Approximately(before, after))
            {
                float snapped = Mathf.Round(after / current.Step) * current.Step;
                current.Set(player.Settings, snapped);
                PersistPlayer();
            }
            Text(R(585, 479, 141, 54), current.Format(current.Min), 23, muted);
            Text(R(975, 479, 139, 54), current.Format(current.Max), 23, muted, true);
            if (Button(R(575, 549, 270, 55), expanded ? "とじる" : "くわしく［見{み}］る", null, 22))
                expanded = !expanded;
            if (expanded)
                Text(R(575, 634, 554, 159), current.Long, 24);
        }

        private void Enemies()
        {
            Panel(R(33, 606, 1134, 76));
            for (int index = 0; index < GameCopy.Enemies.Length; index++)
            {
                string label = (index == enemy ? "● " : "") + GameCopy.Enemies[index];
                if (Button(R(48 + index * 224, 617, 207, 54), label, index == enemy ? mint : null, 24))
                {
                    enemy = index;
                    enemyVariant = 0;
                    ShowEnemy();
                }
            }
            if (Button(R(878, 143, 289, 54), "［色{いろ}］　" + GameCopy.Colors[EnemyColor], palette[EnemyColor], 22))
            {
                enemyVariant = (enemyVariant + 1) % GameCopy.Colors.Length;
                ShowEnemy();
            }
            Panel(R(33, 697, 824, 117));
            Text(R(59, 703, 770, 56), GameCopy.Enemies[enemy], 34, mint, false, true);
            Text(R(59, 756, 770, 45), GameCopy.Traits[enemy], 25);
            if (Button(R(878, 697, 289, 117), "バトル［開始{かいし}］", gold, 33))
                StartSolo(23087 + enemy);
        }

        private void Meter(Rect area, string label, float hp, float max, Color color)
        {
            Text(R(area.x + 15, area.y + 1, area.width - 30, 44), label, 26, color, false, true);
            Rect track = R(area.x + 15, area.y + 46, area.width - 30, 19);
            Fill(track, ink);
            Fill(R(track.x + 3, track.y + 3, (track.width - 6) * Mathf.Clamp01(hp / max), 13), color);
            Text(R(area.x + 15, area.y + 66, area.width - 30, 34), $"HP {Mathf.CeilToInt(hp)} / {Mathf.CeilToInt(max)}",
                21, white, false, true);
        }

        private void Battle()
        {
            var frame = result.Frames[frameIndex];
            float leftHp = localSecond ? frame.EnemyHp : frame.PlayerHp;
            float rightHp = localSecond ? frame.PlayerHp : frame.EnemyHp;
            var leftAction = localSecond ? frame.EnemyAction : frame.PlayerAction;
            var rightAction = localSecond ? frame.PlayerAction : frame.EnemyAction;
            Rect left = R(33, 122, 407, 110);
            Rect right = R(760, 122, 407, 110);
            Panel(left);
            Panel(right);
            Meter(left, "じぶん", leftHp, localSecond ? result.EnemyMaxHp : result.PlayerMaxHp, mint);
            Meter(right, latest.Opponent, rightHp, localSecond ? result.PlayerMaxHp : result.EnemyMaxHp, pink);
            Fill(R(499, 142, 202, 68), ink);
            Text(R(499, 139, 202, 68), $"{elapsed:0.0}" + "［秒{びょう}］", 33, gold, true, true);

            Panel(R(33, 668, 407, 151));
            Panel(R(760, 668, 407, 151));
            Text(R(53, 681, 367, 68), GameCopy.Action(leftAction), 36, mint, true, true);
            Text(R(780, 681, 367, 68), GameCopy.Action(rightAction), 36, pink, true, true);
            Text(R(53, 757, 367, 46), Energy(localSecond ? frame.EnemyAmmo : frame.Ammo), 22, muted, true);
            Text(R(780, 757, 367, 46), Energy(localSecond ? frame.Ammo : frame.EnemyAmmo), 22, muted, true);
            if (Button(R(494, 685, 212, 57), $"×{speed} スピード", null, 21))
                speed = speed == 1 ? 2 : 1;
            if (Button(R(494, 756, 212, 57), "［結果{けっか}］へ", gold, 22))
            {
                meter.PlayOneShot(finish);
                Go(Page.Result);
            }
        }

        private static string Energy(int level) => $"エネルギー {level} / {Paramon.Battle.BattleSimulation.MaxAmmo}";

        private void Result()
        {
            Panel(R(33, 127, 1134, 464));
            Text(R(58, 159, 1084, 148), Outcome(latest.Outcome), 85, OutcomeColor(latest.Outcome), true, true);
            Text(R(58, 322, 1084, 68), "［相手{あいて}］　" + latest.Opponent, 34, white, true);
            Summary(R(72, 412, 1054, 115), latest);
            Text(R(72, 603, 1054, 69), "バトルノートに［保存{ほぞん}］したよ。", 25, ink, true, true);
            if (Button(R(35, 698, 352, 99), "バトルノート", null, 29))
                Go(Page.History);
            if (Button(R(424, 698, 352, 99), networkBattle ? "ホーム" : "バトルの［設定{せってい}］", mint, 29))
            {
                if (networkBattle)
                    LeaveMultiplayer();
                else
                    Go(Page.Settings);
            }
            if (Button(R(813, 698, 352, 99), networkBattle ? "ルームへ" : "もう［一度{いちど}］", gold, 29))
            {
                if (networkBattle)
                    Go(Page.Multiplayer);
                else
                    StartSolo(latest.Seed);
            }
        }

        private void Summary(Rect area, Record record)
        {
            float cell = area.width / 3;
            Metric(R(area.x, area.y, cell - 6, area.height), "じぶんの［残{のこ}］りHP", $"{record.PlayerHp:0}", mint);
            Metric(R(area.x + cell, area.y, cell - 6, area.height), "［相手{あいて}］の［残{のこ}］りHP", $"{record.OpponentHp:0}", pink);
            Metric(R(area.x + 2 * cell, area.y, cell - 6, area.height), "バトル［時間{じかん}］", $"{record.Time:0.0}" + "［秒{びょう}］", gold);
        }

        private void Metric(Rect rect, string label, string value, Color color)
        {
            Fill(rect, ink);
            Text(R(rect.x + 6, rect.y + 3, rect.width - 12, rect.height * .43f), label, 19, muted, true);
            Text(R(rect.x + 6, rect.y + rect.height * .43f, rect.width - 12, rect.height * .56f),
                value, 34, color, true, true);
        }
    }
}
