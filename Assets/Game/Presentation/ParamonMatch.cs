using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private Texture2D[] arenaThumbnails;
    private Texture2D elements;
    private static readonly Color32[] EnemyTints = {
        new Color32(105, 99, 151, 255), new Color32(52, 112, 143, 255), new Color32(166, 70, 61, 255),
        new Color32(62, 116, 76, 255),  new Color32(121, 111, 66, 255), new Color32(112, 69, 130, 255),
        new Color32(40, 113, 126, 255), new Color32(63, 105, 163, 255), new Color32(132, 82, 56, 255),
        new Color32(107, 69, 153, 255)
    };

    private static readonly BattleAction[] StyleActions = {
        BattleAction.Attack, BattleAction.Charge, BattleAction.Guard, BattleAction.Dodge, BattleAction.Heal
    };

    private static readonly string[] ArenaViews = {
        "［街{まち}］を［見{み}］わたす［草原{そうげん}］", "［木々{きぎ}］に［囲{かこ}］まれた［研究所{けんきゅうじょ}］",
        "［岩{いわ}］のあいだを［流{なが}］れる［滝{たき}］"
    };

    private void Enemies()
    {
        int styleCount = GameCopy.Styles.Length;
        int selectedModel = enemy / styleCount;
        int selectedStyle = enemy % styleCount;
        Panel(R(28, 119, 302, 609));
        Text(R(47, 129, 264, 42), "だれとバトル？", 26, white, false, true);
        for (int model = 0; model < GameCopy.Models.Length; model++)
        {
            Rect tile = R(44 + model % 2 * 137, 176 + model / 2 * 108, 129, 101);
            bool selected = selectedModel == model;
            bool pressed = Press(tile);
            bool down = Down(tile);
            Color tint = EnemyTints[model];
            Color edge = selected ? gold : Color.Lerp(tint, white, .29f);
            Plate(R(tile.x, tile.y + 4, tile.width, tile.height), ink, 13);
            Rect face = R(tile.x, tile.y + (down ? 3 : 0), tile.width, tile.height);
            Plate(face, edge, 13);
            Plate(Inset(face, 2), Color.Lerp(tint, white, down ? .3f : .16f), 11, enamel);
            Portrait(R(face.center.x - 48, face.y + 1, 96, 96), model + 1, selectedStyle);

            Rect name = R(face.x + 2, face.yMax - 32, face.width - 4, 30);
            Plate(name, selected ? gold : Color.Lerp(ink, tint, .47f), 9, graphite);
            Text(Inset(name, 1), GameCopy.Models[model], 17, selected ? ink : white, true, true);
            if (selected)
                SelectionTick(new Vector2(face.xMax - 16, face.y + 16));
            if (pressed)
            {
                selectedModel = model;
                enemy = model * styleCount + selectedStyle;
                ShowEnemy();
            }
        }

        ArenaPicker();
        Panel(R(348, 474, 824, 254));
        Text(R(369, 485, 471, 57), GameCopy.Models[selectedModel], 38, white, false, true);
        Text(R(857, 490, 290, 42), "［相手{あいて}］の［戦{たたか}］い［方{かた}］を［選{えら}］ぶ", 20, white,
             true, true);
        for (int style = 0; style < styleCount; style++)
        {
            Rect choice = R(370 + style * 157, 545, 148, 59);
            bool selected = selectedStyle == style;
            bool pressed = Press(choice);
            Rect content = Key(choice, selected ? gold : slate, Down(choice));
            ActionMark(content.x + 20, content.center.y, StyleActions[style]);
            Text(R(content.x + 39, content.y, content.width - 52, content.height), GameCopy.Styles[style], 20,
                 selected ? ink : white, true, true);
            if (selected)
                SelectionTick(new Vector2(content.xMax - 4, content.y + 10));
            if (pressed)
            {
                selectedStyle = style;
                enemy = selectedModel * styleCount + style;
                ShowEnemy();
            }
        }

        Text(R(372, 614, 773, 40), GameCopy.Traits[selectedStyle], 24, gold, false, true);
        Plate(R(371, 661, 777, 48), ink, 10);
        Text(R(382, 663, 99, 44), "［特技{とくぎ}］", 19, aqua, true, true);
        Text(R(491, 663, 646, 44), GameCopy.Abilities[selectedModel], 18);

        if (Button(R(28, 746, 302, 72), "まとめて［対戦{たいせん}］", null, 24))
        {
            batchModel = selectedModel;
            batchEnemies[enemy] = true;
            Go(Page.Batch);
        }
        if (Button(R(348, 746, 229, 72), "パラメータ［調整{ちょうせい}］", null, 22))
            Go(Page.Settings);
        if (Button(R(589, 746, 218, 72), randomSeed ? "ばらばらにはじめる" : "［同{おな}］じはじまり", null,
                   21))
            randomSeed = !randomSeed;
        Rect start = R(823, 742, 349, 76);
        if (Button(start, "バトル［開始{かいし}］", orange, 30))
            StartSolo(SoloSeed(enemy));
        NavigationIcon(R(start.xMax - 62, start.y + 13 + (Down(start) ? 5 : 0), 39, 39), 3, ink);
    }

    private void ArenaPicker()
    {
        arenaThumbnails ??= new[] { Resources.Load<Texture2D>("Grassland"),
                                    Resources.Load<Texture2D>("Ruins"), Resources.Load<Texture2D>("Falls") };
        Panel(R(895, 126, 275, 340));
        Text(R(913, 138, 239, 42), "どこでバトル？", 25, white, false, true);
        for (int index = 0; index < GameCopy.Arenas.Length; index++)
        {
            Rect card = R(911, 181 + index * 80, 243, 73);
            bool pressed = Press(card);
            bool selected = arena == index;
            float y = card.y + (Down(card) ? 3 : 0);
            Plate(R(card.x, card.y + 3, card.width, card.height), ink, 10);
            Plate(R(card.x, y, card.width, card.height), selected ? gold : slate, 10);
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(R(card.x + 3, y + 3, card.width - 6, 47), arenaThumbnails[index],
                                ScaleMode.ScaleAndCrop);
            Rect label = R(card.x + 3, y + 38, card.width - 6, 32);
            Plate(label, selected ? gold : ink, 7);
            Text(label, GameCopy.Arenas[index], 19, selected ? ink : white, true, true);
            if (selected)
                SelectionTick(new Vector2(card.xMax - 17, y + 16));
            if (pressed)
            {
                arena = index;
                if (page == Page.Enemies)
                    ShowEnemy();
            }
        }
        Text(R(910, 418, 245, 37), ArenaViews[arena], 17, white, true);
    }

    private void SelectionTick(Vector2 mark)
    {
        Plate(R(mark.x - 10, mark.y - 10, 20, 20), ink, 10);
        Beam(mark + new Vector2(-5, -1), mark + new Vector2(-1, 3), 2.5f, gold);
        Beam(mark + new Vector2(-1, 3), mark + new Vector2(5, -4), 2.5f, gold);
    }

    private void Battle()
    {
        float finishAge = finishing ? Time.unscaledTime - finishedAt + FinishDuration : 0;
        float lift = Mathf.SmoothStep(0, 1, (finishAge - .35f) / .38f);
        if (lift < 1)
        {
            var resting = GUI.matrix;
            GUI.matrix *= Matrix4x4.Translate(Vector3.down * (-lift * 182));
            CombatHud(frameIndex, elapsed);
            Panel(R(508, 28, 184, 69));
            Text(R(520, 31, 160, 60), $"{elapsed:0.0}［秒{{びょう}}］", 30, white, true, true);
            GUI.matrix = resting;
        }

        if (finishing)
        {
            Color accent = OutcomeColor(latest.Outcome);
            Plate(R(456, 739, 288, 70), ink, 17);
            Plate(R(460, 743, 280, 59), accent, 13, enamel);
            Text(R(467, 743, 266, 55), Outcome(latest.Outcome), 33, ink, true, true);
        }
        else
        {
            if (Button(R(28, 764, 216, 54), $"×{speed} スピード", null, 20))
                speed = speed == 1 ? 2 : 1;
            if (Button(R(916, 764, 256, 54), "［結果{けっか}］へスキップ", null, 20))
                FinishBattle();
        }
    }

    private void CombatHud(int index, float clock)
    {
        CombatSide(R(28, 28, 450, 144), index, clock, true);
        CombatSide(R(722, 28, 450, 144), index, clock, false);
    }

    private void CombatSide(Rect area, int index, float clock, bool left)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        var frames = result.Frames;
        var frame = frames[index];
        bool playerFrame = left != localSecond;
        var action = playerFrame ? frame.PlayerAction : frame.EnemyAction;
        int energy = playerFrame ? frame.Ammo : frame.EnemyAmmo;
        float hp = FrameHp(frame, playerFrame);
        float max = playerFrame ? result.PlayerMaxHp : result.EnemyMaxHp;
        float trail = hp;
        float change = 0;
        float reaction = 0;
        float actionLight = 0;
        for (int i = index; i > 0; i--)
        {
            var moment = frames[i];
            var previous = frames[i - 1];
            float age = clock - moment.Time;
            if (age > .55f)
                break;

            float difference = FrameHp(moment, playerFrame) - FrameHp(previous, playerFrame);
            if (change == 0 && Mathf.Abs(difference) >= .05f)
            {
                change = difference;
                reaction = 1 - Mathf.Clamp01(age / .55f);
            }

            float retained = 1 - Mathf.SmoothStep(0, 1, age / .42f);
            trail = Mathf.Max(trail, Mathf.Lerp(hp, FrameHp(previous, playerFrame), retained));

            var before = playerFrame ? previous.PlayerAction : previous.EnemyAction;
            var current = playerFrame ? moment.PlayerAction : moment.EnemyAction;
            if (current == action && before != current)
                actionLight = Mathf.Max(actionLight, 1 - Mathf.Clamp01(age / .28f));
        }

        Color team = left ? orange : aqua;
        float portraitX = left ? area.x + 13 : area.xMax - 101;
        float textX = left ? area.x + 112 : area.x + 17;
        Rect portrait = R(portraitX, area.y + 13, 88, 118);
        Panel(area);
        Plate(R(left ? area.x + 4 : area.xMax - 10, area.y + 28, 6, 80), team, 3);
        MatchPortrait(portrait, left, team);
        Text(R(textX, area.y + 6, 197, 42), left ? "じぶん" : latest.Opponent, 24, white, false, true);
        Text(R(textX + 198, area.y + 10, 125, 32), $"HP {hp:0.#}/{max:0.#}", 19, team, true, true);
        HealthTrack(R(textX, area.y + 49, 321, 14), hp, max, trail,
                    Color.Lerp(team, white, change > 0 ? reaction * .55f : 0));

        Color actionFace = Color.Lerp(slate, team, .28f + actionLight * .58f);
        Plate(R(textX, area.y + 71, 40, 40), actionFace, 9, graphite);
        string actionName;
        if (action == BattleAction.Attack)
        {
            var element = playerFrame ? frame.PlayerElement : frame.EnemyElement;
            ElementMark(R(textX - 5, area.y + 66, 50, 50), element);
            actionName = GameCopy.Element(element) + "の［弾{たま}］";
        }
        else
        {
            ActionMark(textX + 20, area.y + 91, action);
            actionName = GameCopy.Action(action);
        }
        Text(R(textX + 48, area.y + 67, 272, 46), actionName, 22, white, false, true);
        if (change != 0)
        {
            Rect delta = R(portrait.x - 5, portrait.yMax - 35, 98, 34);
            Plate(delta, change > 0 ? aqua : coral, 8, enamel);
            Text(delta, "HP " + change.ToString("+0.#;−0.#"), 18, ink, true, true);
        }

        Text(R(textX, area.y + 112, 105, 26), "エネルギー", 19, white);
        for (int pip = 0; pip < BattleSimulation.MaxAmmo; pip++)
            Plate(R(textX + 106 + pip * 13, area.y + 118, 10, 14), pip < energy ? team : ink, 3);
        Text(R(textX + 258, area.y + 110, 63, 30), $"{energy}/{BattleSimulation.MaxAmmo}", 21, team, true,
             true);
    }

    private static float FrameHp(BattleFrame frame, bool playerFrame) => playerFrame ? frame.PlayerHp
                                                                                     : frame.EnemyHp;

    private void MatchPortrait(Rect area, bool left, Color team)
    {
        Plate(area, Color.Lerp(ink, team, .55f), 13, graphite);
        Plate(Inset(area, 3), Color.Lerp(ink, team, .27f), 10, graphite);
        float size = Mathf.Min(area.width, area.height);
        var face = R(area.center.x - size / 2, area.center.y - size / 2, size, size);
        if (left || latest.Multiplayer)
            Head(face, left ? player.Outfit : recordedPeerOutfit);
        else
            Portrait(face, latest.Enemy / GameCopy.Styles.Length + 1, latest.Enemy % GameCopy.Styles.Length);
        Plate(R(area.x + 12, area.yMax - 8, area.width - 24, 3), team, 1.5f);
    }

    private void HealthTrack(Rect track, float hp, float max, float trail, Color team)
    {
        Plate(track, ink, 6);
        float filled = track.width * Mathf.Clamp01(hp / max);
        if (trail > hp)
            Plate(R(track.x, track.y, track.width * Mathf.Clamp01(trail / max), track.height), coral, 6);
        Plate(R(track.x, track.y, filled, track.height), team, 6, enamel);
    }

    private void ElementMark(Rect rect, BattleElement element)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        elements ??= Resources.Load<Texture2D>("Elements");
        GUI.DrawTextureWithTexCoords(rect, elements, R((int)element / 3f, 0, 1f / 3, 1));
    }

    private void ActionMark(float x, float y, BattleAction action)
    {
        int tile = action switch { BattleAction.Attack => 0,
                                   BattleAction.Guard => 1,
                                   BattleAction.Dodge => 2,
                                   BattleAction.Heal => 3,
                                   BattleAction.Refill => 4,
                                   BattleAction.Melee => 5,
                                   BattleAction.Move => 6,
                                   BattleAction.Charge or BattleAction.Ability => 7,
                                   _ => 8 };
        MoveIcon(R(x - 26, y - 26, 52, 52), tile);
    }

    private void Result()
    {
        bool won = latest.Outcome > 0;
        Color accent = won ? gold : latest.Outcome < 0 ? coral : white;
        float age = Time.unscaledTime - entered;
        float pop = Mathf.Sin(Mathf.Clamp01(age / .44f) * Mathf.PI) * 12;
        Panel(R(512, 42, 660, 655));

        Rect summary = R(534, 63, 616, 161);
        Plate(summary, Color.Lerp(ink, accent, .28f), 16, graphite);
        Plate(R(summary.x + 5, summary.y + 15, 6, summary.height - 30), accent, 3);
        Text(R(557, 73, 318, 37), "バトルの［結果{けっか}］", 23, white, false, true);
        Text(R(554, 102 - pop, 391, 105), Outcome(latest.Outcome), 71, accent, false, true);

        for (int i = 0; i < 3; i++)
        {
            float x = 972 + i * 29;
            Beam(new Vector2(x - 52, 212), new Vector2(x, 77), i == 0 ? 12 : 6,
                 Color.Lerp(ink, accent, .46f));
        }
        if (won)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(R(918, 55 - pop, 206, 179), cup, ScaleMode.ScaleToFit);
        }
        else
            MatchPortrait(R(970, 88 - pop, 114, 111), false, aqua);

        Plate(R(534, 241, 616, 214), ink, 15);
        Text(R(552, 247, 310, 43), "［残{のこ}］りHP", 24, white, false, true);
        Text(R(859, 247, 271, 43), $"バトルの［時間{{じかん}}］  {latest.Time:0.0}［秒{{びょう}}］", 24, accent, true, true);
        ResultHealth(R(548, 294, 588, 67), true, latest.PlayerHp,
                     localSecond ? result.EnemyMaxHp : result.PlayerMaxHp);
        ResultHealth(R(548, 371, 588, 67), false, latest.OpponentHp,
                     localSecond ? result.PlayerMaxHp : result.EnemyMaxHp);

        Text(R(543, 469, 251, 43), GameCopy.Metrics[resultMetric], 22, muted, false, true);
        Text(R(796, 469, 80, 43), GameCopy.MetricValue(resultMetric, latest.Metrics[resultMetric]), 29, white,
             true, true);
        if (Button(R(888, 463, 257, 57), "［別{べつ}］の［数{かず}］を［見{み}］る", null, 20))
            resultMetric = resultMetric == GameCopy.Metrics.Length - 1 ? 3 : resultMetric + 1;
        Text(R(543, 521, 601, 66),
             resultMetric == 5 ? GameCopy.DodgeRateHelp
                               : "［対戦成績{たいせんせいせき}］に［保存{ほぞん}］したよ。",
             21, muted);
        if (Button(R(534, 601, 616, 73), "バトルをふりかえる", white, 27))
            Go(Page.Replay);

        if (Button(R(28, 26, 150, 60), "〈 もどる", null, 22))
        {
            Go(networkBattle ? Page.Multiplayer : Page.Enemies);
            return;
        }
        if (Button(R(28, 723, 350, 94), "［対戦成績{たいせんせいせき}］", null, 27))
            Go(Page.History);
        if (Button(R(396, 723, 350, 94), networkBattle ? "ホーム" : "パラメータ［調整{ちょうせい}］", null,
                   27))
        {
            if (networkBattle)
                LeaveMultiplayer();
            else
                Go(Page.Settings);
        }
        if (Button(R(764, 723, 408, 94), networkBattle ? "ルームへ" : "もう［一度{いちど}］", orange, 30))
        {
            if (networkBattle)
                Go(Page.Multiplayer);
            else
                StartSolo(latest.Seed);
        }
    }

    private void ResultHealth(Rect area, bool left, float hp, float max)
    {
        Color team = left ? orange : aqua;
        Plate(area, Color.Lerp(ink, team, .12f), 10);
        MatchPortrait(R(area.x + 5, area.y + 5, 58, 57), left, team);
        Text(R(area.x + 77, area.y + 2, 306, 35), left ? "じぶん" : latest.Opponent, 22, white, false, true);
        HealthTrack(R(area.x + 77, area.y + 43, 376, 13), hp, max, hp, team);
        Text(R(area.x + 467, area.y + 8, 116, 48), $"{hp:0.#}/{max:0.#}", 25, team, true, true);
    }
}
}
