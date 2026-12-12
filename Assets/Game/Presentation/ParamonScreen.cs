using System;
using Paramon.Battle;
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
        GUI.matrix =
            Matrix4x4.TRS(new Vector3(safe.x + (safe.width - Width * scale) / 2,
                                      Screen.height - safe.yMax + (safe.height - Height * scale) / 2, 0),
                          Quaternion.identity, new Vector3(scale, scale, 1));

        var full = R(-safe.x / scale - (safe.width / scale - Width) * .5f,
                     -(Screen.height - safe.yMax) / scale - (safe.height / scale - Height) * .5f,
                     Screen.width / scale, Screen.height / scale);
        bool garage = page == Page.Presets || page == Page.History || page == Page.Multiplayer ||
                      page == Page.Batch || page == Page.BatchResult;
        if (Event.current.type == EventType.Repaint)
        {
            if (garage)
                GUI.DrawTexture(full, hangar, ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(full, shade);
        }
        float t = Mathf.Clamp01((Time.unscaledTime - entered) / .24f);
        float slide = (1 - t) * (1 - t) * (1 - t);
        var resting = GUI.matrix;
        GUI.matrix *= Matrix4x4.Translate(Vector3.down * (-slide * 28));
        if (page == Page.Home)
            Home();
        else
        {
            if (page != Page.Battle)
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

        GUI.matrix = resting;
        float touch = (Time.unscaledTime - tapTime) / .24f;
        if (touch < 1 && Event.current.type == EventType.Repaint)
        {
            Color spark = new Color(1, .90f, .58f, 1 - touch);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                var point = tapPoint + dir * (13 + 31 * touch);
                Beam(point, point + dir * (12 - 9 * touch), 4 - 3 * touch, spark);
            }
        }
        float fade = slide;
        if (fade > 0)
            Fill(full, new Color(ink.r, ink.g, ink.b, .60f * fade));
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

        float width = 202 + RubyText.TitleWidth(title, 35);
        Plate(R(27, 34, width, 70), new Color32(4, 8, 16, 165), 22);
        Plate(R(27, 30, width, 69), new Color32(12, 18, 28, 248), 22, graphite);
        for (int i = 0; i < 2; i++)
        {
            float x = 135 + i * 12;
            Beam(new Vector2(x, 84), new Vector2(x + 13, 44), 8, i == 0 ? orange : gold);
        }
        Text(R(181, 26, width - 184, 71), title, 35, white, false, true);
        if (Button(R(25, 24, 99, 78), "", null, 24))
        {
            if (page == Page.Multiplayer)
                LeaveMultiplayer();
            else if (page == Page.History)
                Go(returnFromHistory);
            else if (page == Page.Enemies)
                Go(returnFromEnemies);
            else if (page == Page.Presets)
                Go(Page.Settings);
            else if (page == Page.BatchResult)
                Go(Page.Batch);
            else if (page == Page.Batch)
                Go(returnFromBatch);
            else
                Go(Page.Home);
        }
        Beam(new Vector2(56, 60), new Vector2(93, 60), 7, white);
        Beam(new Vector2(55, 62), new Vector2(72, 45), 7, white);
        Beam(new Vector2(55, 58), new Vector2(72, 75), 7, white);
    }
    private void Enemies()
    {
        Panel(R(30, 123, 295, 691));
        Text(R(48, 138, 255, 44), "［相手{あいて}］", 25, white, false, true);
        for (int model = 0; model < GameCopy.Models.Length; model++)
        {
            if (Button(R(48, 193 + model * 59, 257, 50), GameCopy.Models[model],
                       enemy / 5 == model ? orange : null, 22))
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
                       enemy % 5 == style ? orange : null, 21))
            {
                enemy = enemy / 5 * 5 + style;
                ShowEnemy();
            }
        }
        Text(R(369, 580, 773, 42), GameCopy.EnemyName(enemy), 28, orange, false, true);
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
        if (Button(R(881, 730, 267, 61), "バトル［開始{かいし}］", orange, 26))
            StartSolo(SoloSeed(enemy));
    }

    private void ArenaPicker()
    {
        Panel(R(895, 126, 275, 250));
        Text(R(912, 133, 240, 46), "バトルする［場所{ばしょ}］", 23, white, false, true);
        for (int index = 0; index < GameCopy.Arenas.Length; index++)
        {
            if (Button(R(912, 187 + index * 59, 240, 50), GameCopy.Arenas[index],
                       arena == index ? orange : null, 19))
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
        Meter(left, "じぶん", leftHp, localSecond ? result.EnemyMaxHp : result.PlayerMaxHp, orange);
        Meter(right, latest.Opponent, rightHp, localSecond ? result.PlayerMaxHp : result.EnemyMaxHp, coral);
        Fill(R(499, 142, 202, 68), ink);
        Text(R(499, 139, 202, 68), $"{elapsed:0.0}" + "［秒{びょう}］", 33, gold, true, true);

        Panel(R(33, 668, 407, 151));
        Panel(R(760, 668, 407, 151));
        Text(R(53, 681, 367, 68), GameCopy.Action(leftAction), 36, orange, true, true);
        Text(R(780, 681, 367, 68), GameCopy.Action(rightAction), 36, coral, true, true);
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
        if (Button(R(424, 698, 352, 99), networkBattle ? "ホーム" : "パラメータ［調整{ちょうせい}］", orange,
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
               orange);
        Metric(R(area.x + cell, area.y, cell - 6, area.height), "［相手{あいて}］の［残{のこ}］りHP",
               $"{record.OpponentHp:0}", coral);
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
