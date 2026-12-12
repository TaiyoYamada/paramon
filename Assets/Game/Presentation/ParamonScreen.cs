using System;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const float Width = 1200;
    private const float Height = 850;
    private GUIStyle buttonFeedback;

    private void OnGUI()
    {
        Rect safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / Width, safe.height / Height);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix =
            Matrix4x4.TRS(new Vector3(safe.x + (safe.width - Width * scale) / 2,
                                      Screen.height - safe.yMax + (safe.height - Height * scale) / 2, 0),
                          Quaternion.identity, new Vector3(scale, scale, 1));

        if (page == Page.Home)
            Home();
        else
        {
            Header();
            switch (page)
            {
            case Page.Dress:
                Dress();
                break;
            case Page.Settings:
                Settings();
                break;
            case Page.Enemies:
                Enemies();
                break;
            case Page.Battle:
                Battle();
                break;
            case Page.Result:
                Result();
                break;
            case Page.History:
                History();
                break;
            case Page.Multiplayer:
                Multiplayer();
                break;
            case Page.Presets:
                Presets();
                break;
            case Page.Batch:
                Batch();
                break;
            case Page.BatchResult:
                BatchResult();
                break;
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

    private void Text(Rect rect, string value, int size = 28, Color? color = null, bool center = false,
                      bool bold = false) => RubyText.Draw(rect, value, size, color ?? white, center, bold);

    private void Panel(Rect rect)
    {
        Fill(rect, new Color32(24, 25, 26, 246));
        Fill(R(rect.x, rect.y, 3, rect.height), mint);
    }

    private bool Button(Rect rect, string label, Color? color = null, int size = 26, bool enabled = true,
                        HomeIcon? symbol = null)
    {
        Color face = enabled ? color ?? blue : new Color32(53, 53, 54, 255);
        Rect inside = R(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 5);
        if (symbol.HasValue)
        {
            Chamfer(R(rect.x, rect.y + 5, rect.width, rect.height), new Color(0, 0, 0, .45f), 11);
            Chamfer(rect, new Color32(108, 106, 101, 255), 11);
            Chamfer(inside, face, 9);
        }
        else
        {
            Fill(rect, new Color32(108, 106, 101, 255));
            Fill(inside, face);
        }
        buttonFeedback ??= new GUIStyle(
            GUIStyle.none) { active = new GUIStyleState { background = Texture2D.whiteTexture } };
        Color previous = GUI.backgroundColor;
        GUI.backgroundColor = new Color(1f, 1f, 1f, .2f);
        bool clicked = enabled && GUI.Button(rect, GUIContent.none, buttonFeedback);
        GUI.backgroundColor = previous;

        Color foreground = !enabled ? muted : color.HasValue ? ink : white;
        if (symbol.HasValue)
        {
            const float iconSize = 26;
            var icon = R(inside.center.x - iconSize / 2, inside.y + 11, iconSize, iconSize);
            DrawIcon(icon, symbol.Value, color.HasValue ? foreground : mint);
            inside.yMin = icon.yMax + 2;
        }
        Text(inside, label, size, foreground, true, true);
        if (!clicked)
            return false;
        meter.PlayOneShot(click);
        return true;
    }

    private void Header()
    {
        string title;
        switch (page)
        {
        case Page.Dress:
            title = "きせかえ";
            break;
        case Page.Settings:
            title = "パラメータ［調整{ちょうせい}］";
            break;
        case Page.Enemies:
            title = "［相手{あいて}］を［選{えら}］ぶ";
            break;
        case Page.Battle:
            title = networkBattle ? "みんなでバトル" : "ひとりでバトル";
            break;
        case Page.Result:
            title = "バトルの［結果{けっか}］";
            break;
        case Page.History:
            title = "［対戦成績{たいせんせいせき}］";
            break;
        case Page.Presets:
            title = "［設定{せってい}］を［保存{ほぞん}］";
            break;
        case Page.Batch:
            title = "まとめて［対戦{たいせん}］";
            break;
        case Page.BatchResult:
            title = "まとめて［対戦{たいせん}］した［成績{せいせき}］";
            break;
        default:
            title = "みんなでバトル";
            break;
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
            else if (page == Page.Presets)
                Go(Page.Settings);
            else if (page == Page.BatchResult)
                Go(Page.Batch);
            else if (page == Page.Batch)
                Go(Page.Enemies);
            else
                Go(Page.Home);
        }
    }

    private void Home()
    {
        Wordmark();
        Chamfer(R(28, 696, 1144, 131), new Color32(17, 18, 19, 238), 17);
        if (Button(R(45, 711, 188, 95), "きせかえ", null, 23, symbol: HomeIcon.Style))
            Go(Page.Dress);
        if (Button(R(247, 711, 199, 95), "［対戦成績{たいせんせいせき}］", null, 23,
                   symbol: HomeIcon.Notebook))
            Go(Page.History);
        if (Button(R(460, 711, 237, 95), "パラメータ［調整{ちょうせい}］", null, 23,
                   symbol: HomeIcon.Settings))
            Go(Page.Settings);
        if (Button(R(711, 711, 210, 95), "みんなでバトル", null, 23, symbol: HomeIcon.Players))
            OpenMultiplayer();
        if (Button(R(935, 711, 219, 95), "ひとりでバトル", mint, 24, symbol: HomeIcon.Battle))
            Go(Page.Enemies);
    }

    private void Dress()
    {
        if (Button(R(472, 715, 256, 61), "くるっとまわす", null, 24))
            Stage.Turn(90);
        Panel(R(32, 153, 288, 645));
        Text(R(53, 174, 235, 48), "きせかえるところ", 25, mint, false, true);
        for (int slot = 0; slot < GameCopy.Slots.Length; slot++)
        {
            float y = 239 + slot * 86;
            if (Button(R(53, y, 246, 57),
                       GameCopy.Slots[slot] + " / " + GameCopy.Clothes[slot, player.Outfit[slot]],
                       dressSlot == slot ? mint : null, 23))
                dressSlot = slot;
        }

        Panel(R(879, 497, 289, 301));
        Text(R(900, 513, 247, 44), GameCopy.Slots[dressSlot], 29, mint, false, true);
        for (int piece = 0; piece < 3; piece++)
        {
            if (Button(R(900, 569 + 67 * piece, 247, 54), GameCopy.Clothes[dressSlot, piece],
                       player.Outfit[dressSlot] == piece ? mint : null, 22))
            {
                player.Outfit[dressSlot] = piece;
                PersistPlayer();
                Stage.Show(0, -1, player.Outfit);
            }
        }
    }

    private void Settings()
    {
        Panel(R(28, 124, 396, 700));
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            var item = GameCopy.Settings[index];
            float y = 140 + index * 64;
            bool selected = setting == index;
            if (Button(R(46, y, 358, 55), item.Name + "  " + item.Format(player.Settings.GetValue(index)),
                       selected ? mint : null, 18))
            {
                setting = index;
                Stage.Preview(setting, player.Settings);
            }
        }
        if (Button(R(662, 34, 200, 58), "［対戦成績{たいせんせいせき}］", null, 23))
            Go(Page.History);
        if (Button(R(880, 34, 274, 58), "［設定{せってい}］を［保存{ほぞん}］", mint, 24))
            Go(Page.Presets);

        Panel(R(442, 450, 730, 374));
        var current = GameCopy.Settings[setting];
        string value = current.Format(player.Settings.GetValue(setting));
        if (setting == 1)
            value += "   /   " + GameCopy.Element(player.Settings.PlayerElement());
        Text(R(464, 456, 686, 48), current.Name + "   " + value, 27, white, false, true);
        if (setting == 3)
            Text(
                R(464, 502, 686, 34),
                "［予想{よそう}］ダメージがこの［値{あたい}］とガードの［値{あたい}］に［届{とど}］くと、［攻撃{こうげき}］をやめて［守{まも}］れる。",
                16, muted);
        else if (setting == 4)
            Text(
                R(464, 502, 686, 34),
                "［予想{よそう}］ダメージがこの［値{あたい}］に［届{とど}］くと、ガードするか［横{よこ}］によけることがある。",
                16, muted);
        else if (setting == 1)
            Text(
                R(464, 502, 686, 34),
                "ためる［時間{じかん}］を［変{か}］えると、［弾{たま}］の［種類{しゅるい}］も［変{か}］わる。",
                16, muted);

        const int lastStep = BattleSettings.StepCount - 1;
        int before = player.Settings.GetStep(setting);
        Rect track = R(507, 534, 601, 54);
        Fill(R(track.x, track.center.y - 3, track.width, 6), muted);
        for (int index = 0; index <= lastStep; index++)
        {
            float x = track.x + index * track.width / lastStep;
            Fill(R(x - 2, track.center.y - 9, 4, 18), white);
        }
        Fill(R(track.x + before * track.width / lastStep - 9, track.center.y - 16, 18, 32), mint);
        int after =
            Mathf.RoundToInt(GUI.HorizontalSlider(track, before, 0, lastStep, GUIStyle.none, GUIStyle.none));
        if (Button(R(459, 540, 38, 39), "−", null, 26, before > 0))
            after = before - 1;
        if (Button(R(1118, 540, 38, 39), "+", null, 24, before < lastStep))
            after = before + 1;
        if (before != after)
        {
            player.Settings.SetStep(setting, after);
            Stage.Preview(setting, player.Settings);
            PersistPlayer();
        }

        var limits = BattleSettings.Default();
        limits.SetStep(setting, 0);
        Effects(462, "← " + current.Format(limits.GetValue(setting)), current.Effects[0], current.Effects[1]);
        limits.SetStep(setting, lastStep);
        Effects(815, current.Format(limits.GetValue(setting)) + " →", current.Effects[2], current.Effects[3]);
    }

    private void Effects(float x, string label, string gain, string cost)
    {
        Fill(R(x, 598, 337, 203), ink);
        Text(R(x + 13, 603, 309, 43), label, 25, mint, false, true);
        Text(R(x + 13, 651, 309, 64), "＋ " + gain, 21);
        Text(R(x + 13, 722, 309, 64), "− " + cost, 21, muted);
    }

    private void Enemies()
    {
        Panel(R(30, 123, 295, 691));
        Text(R(48, 138, 255, 44), "［相手{あいて}］", 25, white, false, true);
        for (int model = 0; model < GameCopy.Models.Length; model++)
        {
            if (Button(R(48, 193 + model * 59, 257, 50), GameCopy.Models[model],
                       enemy / 5 == model ? mint : null, 22))
            {
                enemy = model * 5 + enemy % 5;
                ShowEnemy();
            }
        }

        ArenaPicker();
        Panel(R(345, 501, 825, 313));
        for (int style = 0; style < GameCopy.Styles.Length; style++)
        {
            if (Button(R(366 + style * 156, 518, 146, 51), GameCopy.Styles[style],
                       enemy % 5 == style ? mint : null, 21))
            {
                enemy = enemy / 5 * 5 + style;
                ShowEnemy();
            }
        }
        Text(R(369, 580, 773, 42), GameCopy.EnemyName(enemy), 28, mint, false, true);
        Text(R(369, 622, 773, 41), GameCopy.Traits[enemy % 5], 22);
        Text(R(369, 664, 773, 42), GameCopy.Abilities[enemy / 5], 20, muted);
        if (Button(R(369, 730, 245, 61), "まとめて［対戦{たいせん}］", null, 23))
        {
            batchModel = enemy / 5;
            batchEnemies[enemy] = true;
            Go(Page.Batch);
        }
        if (Button(R(630, 730, 235, 61), randomSeed ? "ばらばら" : "［同{おな}］じはじまり", null, 23))
            randomSeed = !randomSeed;
        if (Button(R(881, 730, 267, 61), "バトル［開始{かいし}］", mint, 26))
            StartSolo(SoloSeed(enemy));
    }

    private void ArenaPicker()
    {
        Panel(R(895, 126, 275, 250));
        Text(R(912, 133, 240, 46), "バトルする［場所{ばしょ}］", 23, white, false, true);
        for (int index = 0; index < GameCopy.Arenas.Length; index++)
        {
            if (Button(R(912, 187 + index * 59, 240, 50), GameCopy.Arenas[index],
                       arena == index ? mint : null, 19))
            {
                arena = index;
                if (page == Page.Enemies)
                    ShowEnemy();
            }
        }
    }

    private void Meter(Rect area, string label, float hp, float max, Color color)
    {
        Text(R(area.x + 15, area.y + 1, area.width - 30, 44), label, 26, color, false, true);
        Rect track = R(area.x + 15, area.y + 46, area.width - 30, 19);
        Fill(track, ink);
        Fill(R(track.x + 3, track.y + 3, (track.width - 6) * Mathf.Clamp01(hp / max), 13), color);
        Text(R(area.x + 15, area.y + 66, area.width - 30, 34),
             $"HP {Mathf.CeilToInt(hp)} / {Mathf.CeilToInt(max)}", 21, white, false, true);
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
            FinishBattle();
        }
    }

    private static string Energy(int level) =>
        $"エネルギー {level} / {Paramon.Battle.BattleSimulation.MaxAmmo}";

    private void Result()
    {
        Panel(R(33, 127, 1134, 563));
        Text(R(58, 159, 1084, 148), Outcome(latest.Outcome), 85, OutcomeColor(latest.Outcome), true, true);
        Text(R(58, 322, 1084, 68), "［相手{あいて}］　" + latest.Opponent, 34, white, true);
        Summary(R(72, 412, 1054, 115), latest);
        Text(R(72, 595, 1054, 48),
             GameCopy.Metrics[resultMetric] + "   " +
                 GameCopy.MetricValue(resultMetric, latest.Metrics[resultMetric]),
             25, white, true, true);
        if (Button(R(892, 594, 267, 50), "［別{べつ}］の［数{かず}］を［見{み}］る", null, 20))
            resultMetric = resultMetric == GameCopy.Metrics.Length - 1 ? 3 : resultMetric + 1;
        Text(R(72, 646, 1054, 40),
             resultMetric == 5 ? GameCopy.DodgeRateHelp
                               : "［対戦成績{たいせんせいせき}］に［保存{ほぞん}］したよ。",
             24, white, true, true);
        if (Button(R(35, 698, 352, 99), "［対戦成績{たいせんせいせき}］", null, 29))
            Go(Page.History);
        if (Button(R(424, 698, 352, 99), networkBattle ? "ホーム" : "パラメータ［調整{ちょうせい}］", mint,
                   29))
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
        Metric(R(area.x, area.y, cell - 6, area.height), "じぶんの［残{のこ}］りHP", $"{record.PlayerHp:0}",
               mint);
        Metric(R(area.x + cell, area.y, cell - 6, area.height), "［相手{あいて}］の［残{のこ}］りHP",
               $"{record.OpponentHp:0}", pink);
        Metric(R(area.x + 2 * cell, area.y, cell - 6, area.height), "バトル［時間{じかん}］",
               $"{record.Time:0.0}" + "［秒{びょう}］", gold);
    }

    private void Metric(Rect rect, string label, string value, Color color)
    {
        Fill(rect, ink);
        Text(R(rect.x + 6, rect.y + 3, rect.width - 12, rect.height * .43f), label, 19, muted, true);
        Text(R(rect.x + 6, rect.y + rect.height * .43f, rect.width - 12, rect.height * .56f), value, 34,
             color, true, true);
    }
}
}
