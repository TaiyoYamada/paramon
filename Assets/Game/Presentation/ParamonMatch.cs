using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private Texture2D[] arenaThumbnails;
    private Texture2D elements;
    private Texture2D gauges;
    private Texture2D collectors;
    private Texture2D venues;
    private Texture2D tags;

    private static readonly BattleAction[] StyleActions = { BattleAction.Attack, BattleAction.Charge,
                                                            BattleAction.Guard, BattleAction.Dodge,
                                                            BattleAction.Heal };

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
            Rect face = ModelCard(tile, model, selected);
            Portrait(R(face.center.x - 46, face.y + 2, 92, 61), model + 1, selectedStyle, crop: true);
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
        Text(R(857, 490, 290, 42), "［相手{あいて}］の［戦{たたか}］い［方{かた}］を［選{えら}］ぶ", 20,
             white, true, true);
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

        if (Event.current.type == EventType.Repaint)
        {
            tags ??= Resources.Load<Texture2D>("Tags");
            GUI.DrawTextureWithTexCoords(R(411, 22, 120, 80), tags, R(0, 0, .375f, 1));
            GUI.DrawTextureWithTexCoords(R(555, 22, 200, 80), tags, R(.375f, 0, .625f, 1));
            Text(R(419, 29, 104, 38), "じぶん", 19, ink, true, true);
            Text(R(565, 29, 180, 38), $"［相手{{あいて}}］・{GameCopy.Styles[selectedStyle]}", 19, ink, true,
                 true);
        }
        Record source = ReferenceRecord;
        if (source?.Multiplayer == true)
        {
            Panel(R(766, 15, 406, 92));
            Text(R(776, 19, 386, 40), $"［記録{{きろく}}］ #{referenceNumber}   みんなでバトル", 18, white,
                 true, true);
            Text(R(776, 59, 386, 38), "パラメータだけを［使{つか}］うよ", 18, gold, true, true);
        }
        else if (source != null)
        {
            bool sameEnemy = source.Enemy == enemy;
            bool sameSeed = !randomSeed && FixedSeed(enemy) == source.Seed;
            Panel(R(766, 15, 406, 92));
            Plate(R(778, 27, 66, 66), ink, 9);
            Portrait(R(779, 28, 64, 64), source.Enemy / styleCount + 1, source.Enemy % styleCount);
            Text(R(850, 19, 312, 40), $"［記録{{きろく}}］ #{referenceNumber}   {source.Opponent}", 18, white,
                 true, true);
            Text(R(850, 59, 142, 38),
                 sameEnemy ? "［相手{あいて}］  ［同{おな}］じ" : "［相手{あいて}］  ちがう", 18,
                 sameEnemy ? aqua : gold, true, true);
            string seed = randomSeed ? "［引{ひ}］き［直{なお}］す" : sameSeed ? "［同{おな}］じ" : "ちがう";
            Text(R(994, 59, 168, 38), "シード  " + seed, 18, sameSeed ? aqua : gold, true, true);
        }

        Text(R(372, 614, 773, 40), GameCopy.Traits[selectedStyle], 24, gold, false, true);
        Plate(R(371, 661, 777, 48), ink, 10);
        MoveIcon(R(380, 665, 39, 39), 9);
        Text(R(418, 663, 62, 44), "［特技{とくぎ}］", 19, aqua, true, true);
        Text(R(491, 663, 646, 44), GameCopy.Abilities[selectedModel], 18);

        if (Button(R(28, 746, 302, 72), "まとめて［対戦{たいせん}］", null, 24))
        {
            batchModel = selectedModel;
            batchEnemies[enemy] = true;
            Go(Page.Batch);
        }
        if (Button(R(348, 746, 229, 72), "パラメータ［調整{ちょうせい}］", white, 19,
                   symbol: HomeIcon.Settings))
            Go(Page.Settings);
        SeedKey(R(589, 746, 238, 72));
        Rect start = R(840, 742, 332, 76);
        if (Button(start, "バトル［開始{かいし}］", orange, 30))
            StartSolo(SoloSeed(enemy));
        NavigationIcon(R(start.xMax - 62, start.y + 13 + (Down(start) ? 5 : 0), 39, 39), 3);
    }

    private Rect ModelCard(Rect area, int model, bool selected)
    {
        bool down = Down(area);
        Rect face = down ? Inset(area, 1.5f) : area;
        if (down)
            face.y += 2;
        if (Event.current.type == EventType.Repaint)
        {
            collectors ??= Resources.Load<Texture2D>("Collectors");
            int frame = model + (selected ? GameCopy.Models.Length : 0);
            GUI.DrawTextureWithTexCoords(face, collectors,
                                         R(frame % 4 * .25f, .8f - frame / 4 * .2f, .25f, .2f));
        }
        Text(R(face.x + 5, face.yMax - 37, face.width - 10, 31), GameCopy.Models[model],
             face.width > 140 ? 20 : 17, selected ? ink : white, true, true);
        return face;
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
            venues ??= Resources.Load<Texture2D>("Venues");
            Rect face = card;
            face.y += InstrumentKey(card, venues, selected);
            if (Event.current.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                GUI.color = selected ? white : Color.Lerp(ink, white, .79f);
                GUI.DrawTexture(R(face.x + 7, face.y + 9, 138, 55), arenaThumbnails[index],
                                ScaleMode.ScaleToFit);
                GUI.color = previous;
            }
            Text(R(face.x + 147, face.y + 3, 91, 67), GameCopy.Arenas[index], 17, white, true, true);
            if (selected)
                SelectionTick(new Vector2(face.x + 17, face.y + 18));
            if (pressed)
            {
                arena = index;
                if (page == Page.Enemies)
                    ShowEnemy();
            }
        }
        Text(R(910, 418, 245, 37), "［場所{ばしょ}］はバトルに［影響{えいきょう}］しない", 16, muted, true);
    }

    private void SelectionTick(Vector2 mark)
    {
        Plate(R(mark.x - 10, mark.y - 10, 20, 20), ink, 10);
        Beam(mark + new Vector2(-5, -1), mark + new Vector2(-1, 3), 2.5f, gold);
        Beam(mark + new Vector2(-1, 3), mark + new Vector2(5, -4), 2.5f, gold);
    }

    private void Battle()
    {
        float openingAge = OpeningAge;
        if (openingAge < OpeningDuration)
            BattleOpening(openingAge);

        float finishAge = finishing ? Time.time - finishStarted : 0;
        float lift = Mathf.SmoothStep(0, 1, (finishAge - .35f) / .38f);
        float arrival = Mathf.SmoothStep(0, 1, 1 - (OpeningDuration - openingAge) / .19f);
        if (lift < 1 && arrival > 0)
        {
            var resting = GUI.matrix;
            float travel = 182 + Mathf.Max(0, resting.m13 / resting.m11);
            GUI.matrix *= Matrix4x4.Translate(Vector3.down * ((lift + 1 - arrival) * travel));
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

    private void BattleOpening(float age)
    {
        if (Event.current.type != EventType.Repaint || age >= .75f)
            return;

        float exit = Mathf.SmoothStep(0, 1, (age - .61f) / .14f);
        float opacity = Mathf.SmoothStep(0, 1, age / .08f) * (1 - exit);
        float approach = Mathf.Clamp01(age / .18f);
        float slide = 1 - approach * approach * (3 - 2 * approach);
        OpeningName(28 - 475 * slide, 74, networkBattle ? player.Name : "じぶん", orange, opacity, 1, age);
        OpeningName(722 + 475 * slide, 74, latest.Opponent, aqua, opacity, -1, age);

        float impact = Mathf.Clamp01((age - .095f) / .10f);
        if (impact <= 0)
            return;

        float bounce = Mathf.Clamp01((age - .195f) / .19f);
        float size = Mathf.Lerp(.67f, 1.06f, impact) - .06f * bounce;
        float y = 425 - 21 * (1 - impact) - 7 * Mathf.Sin(Mathf.PI * bounce) - 9 * exit;
        var tint = GUI.color;
        GUI.color = new Color(1, 1, 1, opacity * Mathf.SmoothStep(0, 1, impact));
        GUI.DrawTexture(R(600 - 105 * size, y - 70 * size, 210 * size, 140 * size), versus);
        GUI.color = tint;
    }

    private void OpeningName(float x, float y, string name, Color team, float opacity, float direction,
                             float age)
    {
        float streak = Mathf.SmoothStep(0, 1, age / .07f) * (1 - Mathf.SmoothStep(0, 1, (age - .16f) / .20f));
        float tail = x + (direction > 0 ? 18 : 432);
        Vector2 light = new Vector2(tail + 67 * direction, y - 2);
        Color glow = team;
        glow.a = .24f * streak * opacity;
        Beam(light - new Vector2(144 * direction, -18), light, 11, glow);
        glow.a = .84f * streak * opacity;
        Beam(light - new Vector2(144 * direction, -18), light, 2.5f, glow);
        glow.a = .60f * streak * opacity;
        Beam(light - new Vector2(89 * direction, -3), light + new Vector2(20 * direction, -12), 2, glow);

        Color previous = GUI.color;
        GUI.color = new Color(1, 1, 1, opacity);
        GUI.DrawTextureWithTexCoords(R(x, y, 450, 100), lineup, R(0, direction > 0 ? .5f : 0, 1, .5f));
        GUI.color = previous;
        Text(R(x + 60, y + 12, 330, 70), name, 32, new Color(white.r, white.g, white.b, opacity), true, true);

        float spark =
            Mathf.SmoothStep(0, 1, (age - .14f) / .06f) * (1 - Mathf.SmoothStep(0, 1, (age - .20f) / .15f));
        float reach = 7 * spark;
        Vector2 point = new Vector2(x + (direction > 0 ? 396 : 54), y + 7);
        var flash = new Color(white.r, white.g, white.b, opacity * spark);
        Beam(point - new Vector2(reach * .6f, 0), point + new Vector2(reach * .6f, 0), 1.5f, flash);
        Beam(point - new Vector2(0, reach), point + new Vector2(0, reach), 1.5f, flash);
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

            float retained = 1 - Mathf.SmoothStep(0, 1, (age - .11f) / .44f);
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
        gauges ??= Resources.Load<Texture2D>("Gauges");
        GUI.DrawTextureWithTexCoords(area, gauges, R(0, left ? .5f : 0, 1, .5f));
        MatchPortrait(portrait, left, team, framed: false);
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
        if (change != 0 && reaction > 0)
        {
            float bounce = Mathf.Sin(Mathf.Clamp01((1 - reaction) * 3.5f) * Mathf.PI);
            Rect delta = R(portrait.x - 5, portrait.yMax - 35 - bounce * 3, 98, 34);
            Plate(R(delta.x, delta.y + 3, delta.width, delta.height), ink, 8);
            Plate(delta, change > 0 ? aqua : coral, 8, enamel);
            Text(delta, "HP " + change.ToString("+0.#;−0.#"), 18, ink, true, true);
        }
        else
            Plate(R(portrait.x + 13, portrait.yMax - 10, portrait.width - 26, 3), team, 1.5f);

        Text(R(textX, area.y + 112, 105, 26), "エネルギー", 19, white);
        Color battery = energy <= 2 ? gold : team;
        for (int pip = 0; pip < BattleSimulation.MaxAmmo; pip++)
            Plate(R(textX + 106 + pip * 12, area.y + 117, 9, 15), pip < energy ? battery : ink, 3, graphite);
        Text(R(textX + 254, area.y + 110, 67, 30), $"{energy}/{BattleSimulation.MaxAmmo}", 21, battery, true,
             true);
    }

    private static float FrameHp(BattleFrame frame, bool playerFrame) => playerFrame ? frame.PlayerHp
                                                                                     : frame.EnemyHp;

    private void MatchPortrait(Rect area, bool left, Color team, bool framed = true)
    {
        if (framed)
        {
            Plate(area, Color.Lerp(ink, team, .55f), 13, graphite);
            Plate(Inset(area, 3), Color.Lerp(ink, team, .27f), 10, graphite);
        }
        bool playerHead = left || latest.Multiplayer;
        float size = framed ? Mathf.Min(area.width, area.height) : playerHead ? 95 : 82;
        float y = area.center.y - (framed ? 0 : 10);
        var face = R(area.center.x - size / 2, y - size / 2, size, size);
        if (playerHead)
            Head(face, left ? player.Outfit : recordedPeerOutfit);
        else
            Portrait(face, latest.Enemy / GameCopy.Styles.Length + 1, latest.Enemy % GameCopy.Styles.Length);
        if (framed)
            Plate(R(area.x + 12, area.yMax - 8, area.width - 24, 3), team, 1.5f);
    }

    private void HealthTrack(Rect track, float hp, float max, float trail, Color team)
    {
        Plate(track, ink, 6);
        float filled = track.width * Mathf.Clamp01(hp / max);
        if (trail > hp)
            Plate(R(track.x, track.y, track.width * Mathf.Clamp01(trail / max), track.height), coral, 6);
        Plate(R(track.x, track.y, filled, track.height), team, 6, enamel);
        if (filled > 11)
        {
            Plate(R(track.x + 5, track.y + 1, filled - 10, 2), new Color(1, 1, 1, .34f), 1);
            Plate(R(track.x + filled - 5, track.y + 3, 3, track.height - 6), Color.Lerp(team, white, .8f),
                  1.5f);
        }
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
                                   BattleAction.Charge => 7,
                                   BattleAction.Ability => 9,
                                   _ => 8 };
        MoveIcon(R(x - 26, y - 26, 52, 52), tile);
    }

    private void Result()
    {
        bool won = latest.Outcome > 0;
        Color accent = won ? gold : latest.Outcome < 0 ? coral : white;
        float age = Time.unscaledTime - entered;
        float pop = Mathf.Sin(Mathf.Clamp01(age / .44f) * Mathf.PI) * 9;
        Panel(R(512, 42, 660, 655));

        if (Event.current.type == EventType.Repaint)
            GUI.DrawTextureWithTexCoords(R(525, 48, 634, 158), finishBoard,
                                         R(0, (latest.Outcome + 1) / 3f, 1, 1f / 3));
        Text(R(585, 61, 201, 34), "バトルの［結果{けっか}］", 21, white, true, true);
        Text(R(580, 96, 212, 96), Outcome(latest.Outcome), latest.Outcome == 0 ? 46 : 62, accent, true, true);
        if (won)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(R(892, 35 - pop, 209, 180), cup, ScaleMode.ScaleToFit);
        }
        else
        {
            var face = R(935, 64 - pop, 119, 119);
            Plate(face, Color.Lerp(ink, accent, .22f), 12, graphite);
            if (latest.Multiplayer)
                Head(face, recordedPeerOutfit);
            else
                Portrait(face, latest.Enemy / GameCopy.Styles.Length + 1,
                         latest.Enemy % GameCopy.Styles.Length);
            if (Event.current.type == EventType.Repaint)
            {
                crest ??= Resources.Load<Texture2D>("Crest");
                GUI.DrawTexture(R(face.center.x - 154, face.center.y - 77, 308, 154), crest);
            }
        }

        Plate(R(534, 214, 616, 209), ink, 15);
        Text(R(552, 218, 300, 43), "［残{のこ}］りHP", 24, white, false, true);
        Text(R(859, 218, 271, 43), $"バトルの［時間{{じかん}}］  {latest.Time:0.0}［秒{{びょう}}］", 24,
             accent, true, true);
        ResultHealth(R(548, 265, 588, 67), true, latest.PlayerHp,
                     localSecond ? result.EnemyMaxHp : result.PlayerMaxHp);
        ResultHealth(R(548, 342, 588, 67), false, latest.OpponentHp,
                     localSecond ? result.PlayerMaxHp : result.EnemyMaxHp);

        ResultStat(R(534, 433, 200, 55), 3);
        ResultStat(R(742, 433, 200, 55), 4);
        ResultStat(R(950, 433, 200, 55), 5);
        ResultStat(R(534, 493, 200, 55), 6);
        ResultStat(R(742, 493, 408, 55), 7);
        var stats = localSecond ? result.EnemyStats : result.PlayerStats;
        string fact = resultMetric switch {
            3 =>
                "［弾{たま}］を［撃{う}］った［回数{かいすう}］と［直接攻撃{ちょくせつこうげき}］の［回数{かいすう}］を［合{あ}］わせたよ。",
            4 =>
                $"［攻撃{{こうげき}}］{stats.Attacks}［回{{かい}}］のうち{stats.Hits}［回{{かい}}］ヒット。ガードされた［分{{ぶん}}］もふくむよ。",
            5 => GameCopy.DodgeRateHelp,
            6 => "［回復{かいふく}］で、じっさいに［増{ふ}］えたHPの［合計{ごうけい}］だよ。",
            7 => "エネルギーが 0 になった［回数{かいすう}］だよ。",
            _ when!networkBattle &&!randomSeed &&notebook.Entries.Count ==
                1 =>
                "［設定{せってい}］を1つ［変{か}］えて、［次{つぎ}］の［結果{けっか}］と［比{くら}］べてみよう。",
            _ => "［対戦成績{たいせんせいせき}］に［保存{ほぞん}］したよ。［数{かず}］をタップしてみよう。"
        };
        Text(R(539, 550, 606, 49), fact, 20, muted, true);
        if (Button(R(534, 601, 616, 73), "▶   バトルをふりかえる", white, 26))
            Go(Page.Replay);

        if (ShowResultComparison)
            ResultComparison(notebook.Entries[ComparisonIndex]);

        if (Button(R(28, 26, 150, 60), "〈 もどる", null, 22))
        {
            Go(networkBattle ? Page.Multiplayer : Page.Enemies);
            return;
        }
        bool compare = notebook.Entries.Count > 1;
        string compareLabel = resultReferenceNumber > 0
                                  ? $"［記録{{きろく}}］ #{resultReferenceNumber} と［比{{くら}}］べる"
                              : compare ? "［前{まえ}］の［記録{きろく}］と［比{くら}］べる"
                                        : "［対戦成績{たいせんせいせき}］";
        if (Button(R(28, 723, 350, 94), compareLabel, null, 25, symbol: HomeIcon.Notebook))
        {
            firstRecord = 0;
            secondRecord = ComparisonIndex;
            historyOffset = 0;
            historyChangesOnly = compare;
            largeSettings = false;
            if (resultMetric >= 3)
                historyMetric = resultMetric;
            Go(Page.History);
        }
        if (Button(R(396, 723, 350, 94), networkBattle ? "ホーム" : "パラメータ［調整{ちょうせい}］",
                   networkBattle ? null : orange, 25, symbol: networkBattle ? null : HomeIcon.Settings))
        {
            if (networkBattle)
                LeaveMultiplayer();
            else
                Go(Page.Settings);
        }
        string again = randomSeed ? "シードを［引{ひ}］き［直{なお}］して［再戦{さいせん}］"
                                  : "［同{おな}］じシードで［再戦{さいせん}］";
        if (Button(R(764, 723, 408, 94), networkBattle ? "ルームへ" : again, networkBattle ? orange : null,
                   28))
        {
            if (networkBattle)
                Go(Page.Multiplayer);
            else
                StartSolo(SoloSeed(enemy));
        }
    }

    private void ResultComparison(Record previous)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Panel(R(28, 519, 460, 178));
        bool sameOpponent = previous.Enemy == latest.Enemy && previous.Opponent == latest.Opponent;
        bool sameSeed = previous.Seed == latest.Seed;
        Text(R(46, 531, 101, 47), "［相手{あいて}］ " + (sameOpponent ? "［同{おな}］じ" : "ちがう"), 16,
             sameOpponent ? white : gold, true, true);
        Text(R(149, 531, 112, 47), "シード " + (sameSeed ? "［同{おな}］じ" : "ちがう"), 16,
             sameSeed ? white : gold, true, true);
        Rect previousTag = R(267, 541, 87, 31);
        Rect currentTag = R(384, 541, 87, 31);
        Plate(previousTag, aqua, 7, enamel);
        Plate(currentTag, orange, 7, enamel);
        Text(previousTag, resultReferenceNumber > 0 ? $"B #{resultReferenceNumber}" : "B ［前{まえ}］", 18,
             ink, true, true);
        Text(currentTag, "A ［今回{こんかい}］", 18, ink, true, true);
        ResultComparisonArrow(556);

        int changed = 0;
        string changedName = "";
        string previousValue = "";
        string currentValue = "";
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            if (previous.Settings.GetStep(index) == latest.Settings.GetStep(index))
                continue;
            changed++;
            if (changed == 1)
            {
                var item = GameCopy.Settings[index];
                changedName = item.Name;
                previousValue = item.Format(previous.Settings.GetValue(index));
                currentValue = item.Format(latest.Settings.GetValue(index));
            }
        }

        Plate(R(42, 583, 432, 46), ink, 8);
        if (changed == 0)
            Text(R(48, 583, 418, 46), "［設定{せってい}］はすべて［同{おな}］じ", 19, white, false, true);
        else
        {
            Text(R(48, 583, 215, changed == 1 ? 46 : 27), changedName, 17, white, false, true);
            if (changed > 1)
                Text(R(48, 607, 215, 20), $"ほかに {changed - 1} こ", 15, muted, false, true);
            ResultComparisonValues(583, previousValue, currentValue);
        }

        string metricName;
        if (resultMetric >= 3)
        {
            metricName = GameCopy.Metrics[resultMetric];
            string unit = resultMetric == 6                        ? " HP"
                          : resultMetric == 3 || resultMetric == 7 ? "［回{かい}］"
                                                                   : "";
            previousValue = HistoryMetric(previous, resultMetric);
            currentValue = HistoryMetric(latest, resultMetric);
            if (previousValue != "―")
                previousValue += unit;
            if (currentValue != "―")
                currentValue += unit;
        }
        else
        {
            float playerChange =
                Mathf.Abs(Mathf.Round(latest.PlayerHp * 10) - Mathf.Round(previous.PlayerHp * 10));
            float opponentChange =
                Mathf.Abs(Mathf.Round(latest.OpponentHp * 10) - Mathf.Round(previous.OpponentHp * 10));
            bool playerHp = playerChange >= opponentChange;
            metricName = (playerHp ? "じぶん" : "［相手{あいて}］") + "の［残{のこ}］りHP";
            previousValue = GameCopy.MetricValue(1, playerHp ? previous.PlayerHp : previous.OpponentHp);
            currentValue = GameCopy.MetricValue(1, playerHp ? latest.PlayerHp : latest.OpponentHp);
        }
        Plate(R(42, 635, 432, 46), ink, 8);
        Text(R(48, 635, 215, 46), metricName, 18, white, false, true);
        ResultComparisonValues(635, previousValue, currentValue);
    }

    private void ResultComparisonValues(float y, string previousValue, string currentValue)
    {
        Rect previousDisplay = R(267, y + 4, 87, 38);
        Rect currentDisplay = R(384, y + 4, 87, 38);
        Plate(previousDisplay, Color.Lerp(ink, aqua, .18f), 6, graphite);
        Plate(currentDisplay, Color.Lerp(ink, orange, .18f), 6, graphite);
        Text(previousDisplay, previousValue, 21, aqua, true, true);
        Text(currentDisplay, currentValue, 21, orange, true, true);
        ResultComparisonArrow(y + 23);
    }

    private void ResultComparisonArrow(float y)
    {
        var tip = new Vector2(376, y);
        Beam(new Vector2(362, y), tip, 2, muted);
        Beam(tip, new Vector2(371, y - 5), 2, muted);
        Beam(tip, new Vector2(371, y + 5), 2, muted);
    }

    private void ResultStat(Rect area, int metric)
    {
        if (Press(area))
            resultMetric = resultMetric == metric ? -1 : metric;
        bool selected = metric == resultMetric;
        Rect content = Key(area, selected ? gold : slate, Down(area));
        Color text = selected ? ink : white;
        Text(R(content.x + 10, content.y, content.width - 93, content.height), GameCopy.Metrics[metric], 20,
             text, false, true);
        Text(R(content.xMax - 85, content.y, 77, content.height),
             GameCopy.MetricValue(metric, latest.Metrics[metric]), 26, text, true, true);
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
