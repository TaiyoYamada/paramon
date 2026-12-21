using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private Texture2D[] arenaThumbnails;
    private Texture2D elements;
    private Texture2D abilities;
    private Texture2D gauges;
    private Texture2D venues;
    private Texture2D tags;

    private const int EnemiesPerPage = 10;
    private int enemyRosterPage;
    private int visibleEnemy = -1;
    private int batchRosterPage;
    private int batchPreviewEnemy;

    private void BattleMode()
    {
        Rect solo = R(65, 167, 516, 581);
        Rect pair = R(619, 167, 516, 581);
        Panel(solo);
        Panel(pair);
        Head(R(131, 230, 220, 220), player.Outfit);
        Portrait(R(319, 239, 194, 194), enemy + 1);
        Badge(R(750, 207, 254, 254), ButtonIcon.Players);

        Text(R(96, 470, 454, 63), L.T("match.solo_hint"), 26, white, true, true);
        Text(R(650, 470, 454, 63), L.T("match.pair_hint"), 26, white, true, true);

        bool playSolo = Press(solo, true);
        bool playTogether = Press(pair, true);
        Rect soloLabel = Key(R(96, 567, 454, 117), orange, Down(solo));
        Rect pairLabel = Key(R(650, 567, 454, 117), aqua, Down(pair));
        Text(soloLabel, L.T("match.solo"), 37, ink, true, true);
        Text(pairLabel, L.T("homeart.local_play"), 37, ink, true, true);
        if (playSolo)
            Go(Page.Enemies);
        else if (playTogether)
            OpenMultiplayer();
    }

    private void Enemies()
    {
        if (visibleEnemy != enemy)
        {
            visibleEnemy = enemy;
            enemyRosterPage = enemy / EnemiesPerPage;
        }

        // 会場と相手を入れ替えた時も、同じ場所で構えと技を見比べられる。
        arenaThumbnails ??= new[] { Resources.Load<Texture2D>("Grassland"),
                                    Resources.Load<Texture2D>("Ruins"), Resources.Load<Texture2D>("Falls") };
        for (int i = 0; i < arenaThumbnails.Length; i++)
        {
            Rect stage = R(416 + 113 * i, 18, 109, 88);
            if (PictureKey(stage, arenaThumbnails[i], 0, white, GameCopy.Arenas[i], arena == i, 17))
            {
                arena = i;
                ShowEnemy();
            }
        }

        Panel(R(28, 471, 1144, 260));
        for (int index = 0; index < GameCopy.Models.Length / EnemiesPerPage; index++)
        {
            int firstOnPage = index * EnemiesPerPage;
            if (Button(R(44, 487 + index * 77, 132, 72),
                       $"{firstOnPage + 1} – {firstOnPage + EnemiesPerPage}",
                       enemyRosterPage == index ? gold : slate, 22))
                enemyRosterPage = index;
        }
        int first = enemyRosterPage * EnemiesPerPage;
        for (int slot = 0; slot < EnemiesPerPage; slot++)
        {
            int opponent = first + slot;
            Rect tile = R(188 + slot % 5 * 194, 482 + slot / 5 * 117, 190, 116);
            if (EnemyCard(tile, opponent, enemy == opponent))
            {
                enemy = opponent;
                visibleEnemy = opponent;
                ShowEnemy();
            }
        }

        Panel(R(722, 117, 450, 345));
        Text(R(745, 127, 405, 58), GameCopy.EnemyName(enemy), 35, white, false, true);
        var move = GameCopy.EnemyMoves[enemy];
        EnemyMoveIcon(R(737, 190, 85, 85), enemy);
        Text(R(828, 178, 321, 51), move.Name, 26, gold, false, true);
        Text(R(828, 225, 321, 62), move.Attack, 21);
        MoveHint(R(740, 291, 414, 74), move.Hint);
        if (PlayingMovePreview)
        {
            if (Button(R(741, 375, 412, 70), L.T("match.stop_move"), gold, 25))
                StopMovePreview();
        }
        else
        {
            if (Button(R(741, 375, 201, 70), L.T("match.view_model"), white, 21) ||
                Press(R(292, 180, 420, 285)))
                Go(Page.Showcase);
            if (Button(R(948, 375, 205, 70), L.T("match.watch_move"), aqua, 23))
                PlayMovePreview();
        }

        if (!PlayingMovePreview && Event.current.type == EventType.Repaint)
        {
            tags ??= Resources.Load<Texture2D>("Tags");
            GUI.DrawTextureWithTexCoords(R(137, 107, 108, 70), tags, R(0, 0, .375f, 1));
            GUI.DrawTextureWithTexCoords(R(487, 107, 170, 68), tags, R(.375f, 0, .625f, 1));
            Text(R(139, 111, 104, 38), L.T("lobby.you"), 19, ink, true, true);
            Text(R(488, 111, 168, 38), L.T("batch.opponent"), 19, ink, true, true);
        }
        Record source = ReferenceRecord;
        if (source?.Multiplayer == true)
        {
            Panel(R(766, 15, 406, 92));
            Text(R(776, 19, 386, 40), L.F("match.log_local_play", referenceNumber), 18, white, true, true);
            Text(R(776, 59, 386, 38), L.T("match.use_these_settings"), 18, gold, true, true);
        }
        else if (source != null)
        {
            bool current = CurrentEnemy(source);
            Panel(R(766, 15, 406, 92));
            if (current)
            {
                bool sameEnemy = source.Enemy == enemy;
                Plate(R(778, 27, 66, 66), ink, 9);
                Portrait(R(779, 28, 64, 64), source.Enemy + 1);
                Text(R(850, 19, 312, 40), L.F("match.log", referenceNumber, source.DisplayName), 18, white,
                     true, true);
                Text(R(850, 59, 312, 38), sameEnemy ? L.T("match.same_opponent") : L.T("match.new_opponent"),
                     18, sameEnemy ? aqua : gold, true, true);
            }
            else
            {
                Text(R(776, 19, 386, 40), L.F("match.log", referenceNumber, source.DisplayName), 18, white,
                     true, true);
                Text(R(776, 59, 386, 38), L.T("match.use_these_settings"), 18, gold, true, true);
            }
        }

        else
        {
            Plate(R(766, 23, 398, 74), new Color32(16, 21, 31, 213), 15);
            Text(R(780, 27, 371, 32), L.T("match.pick_an_arena"), 22, white, true, true);
            bool familiar = AlreadyPracticed(enemy);
            Text(R(780, 59, 371, 33), L.T(familiar ? "rl.trainedRival" : "rl.unseenRival"), 18,
                 familiar ? aqua : gold, true, true);
        }

        if (Button(R(28, 746, 350, 72), L.T("match.batch"), null, 17))
        {
            batchPreviewEnemy = enemy;
            batchRosterPage = enemy / EnemiesPerPage;
            batchEnemies[enemy] = true;
            Go(Page.Batch);
        }
        if (Button(R(390, 746, 350, 72), L.T("rl.rewardsShort"), white, 20, symbol: ButtonIcon.Settings))
            Go(Page.Learning);
        if (Button(R(752, 746, 420, 72), L.T("rl.testBattle"), aqua, 22))
            StartSolo(SoloSeed(enemy));
    }

    private void Showcase()
    {
        RotateModel(R(0, 110, 1200, 581));
        Plate(R(790, 33, 307, 54), ink, 14);
        Text(R(801, 35, 285, 48), L.T("lab.swipe_to_turn"), 20, white, true);
        TurnKey(R(722, 27, 76, 76), true, false);
        TurnKey(R(1090, 27, 76, 76), false, false);

        // 端まで送っても、今見ている相手は中央に残す。
        int count = GameCopy.Models.Length;
        int next = enemy;
        if (Button(R(30, 705, 93, 110), "", symbol: ButtonIcon.PreviousPage))
            next = (enemy + count - 1) % count;
        if (Button(R(1077, 705, 93, 110), "", symbol: ButtonIcon.NextPage))
            next = (enemy + 1) % count;
        for (int i = -2; i <= 2; i++)
        {
            int model = (enemy + i + count) % count;
            if (EnemyCard(R(508 + i * 189, i == 0 ? 683 : 702, 184, 119), model, i == 0))
                next = model;
        }
        if (next != enemy)
        {
            enemy = next;
            Stage.Show(enemy + 1, -1, null, arena: arena, showcase: true);
        }
    }

    private bool EnemyCard(Rect area, int opponent, bool selected)
    {
        Color backdrop = (opponent + 1) switch {
            1 or 5 or 8 or 15 or 24 or
            29 => new Color32(100, 179, 198, 255),
            2 or 7 or 12 or 16 or 18 or 20 or
            27 => new Color32(246, 149, 86, 255),
            3 or 10 or 11 or 14 or 21 or 23 or
            26 => new Color32(82, 191, 160, 255),
            4 or 9 or 17 or 25 or
            28 => new Color32(177, 135, 206, 255),
            _ => new Color32(126, 140, 205, 255),
        };
        return PictureKey(area, null, opponent + 1, backdrop, GameCopy.EnemyName(opponent), selected,
                          area.height > 105 ? 20 : 17);
    }

    private void EnemyMoveIcon(Rect area, int opponent)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        abilities ??= Resources.Load<Texture2D>("Abilities");
        GUI.DrawTextureWithTexCoords(area, abilities,
                                     R(opponent % 5 / 5f, (5 - opponent / 5) / 6f, 1f / 5, 1f / 6));
    }

    private void MoveHint(Rect area, string hint)
    {
        Plate(area, ink, 12);
        Text(R(area.x + 12, area.y + 6, 71, area.height - 12), L.T("batch.dodge_tip"), 19, aqua, true, true);
        Text(R(area.x + 88, area.y + 4, area.width - 102, area.height - 8), hint, 20, white, false, true);
    }

    private void RosterPages(Rect area, ref int index)
    {
        int pageCount = GameCopy.Models.Length / EnemiesPerPage;
        if (Button(R(area.x, area.y, 57, area.height), "", enabled: index > 0,
                   symbol: ButtonIcon.PreviousPage))
            index--;
        if (Button(R(area.xMax - 57, area.y, 57, area.height), "", enabled: index + 1 < pageCount,
                   symbol: ButtonIcon.NextPage))
            index++;
        Text(R(area.x + 65, area.y, area.width - 130, area.height), $"{index + 1} / {pageCount}", 19, white,
             true, true);
    }

    private void ArenaPicker()
    {
        arenaThumbnails ??= new[] { Resources.Load<Texture2D>("Grassland"),
                                    Resources.Load<Texture2D>("Ruins"), Resources.Load<Texture2D>("Falls") };
        Panel(R(895, 124, 275, 478));
        Text(R(913, 138, 239, 42), L.T("match.pick_an_arena"), 25, white, false, true);
        for (int index = 0; index < GameCopy.Arenas.Length; index++)
        {
            Rect card = R(911, 192 + index * 116, 243, 105);
            bool pressed = Press(card);
            bool selected = arena == index;
            venues ??= Resources.Load<Texture2D>("Venues");
            Rect face = card;
            face.y += InstrumentKey(card, venues, selected);
            if (Event.current.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                GUI.color = selected ? white : Color.Lerp(ink, white, .79f);
                GUI.DrawTexture(R(face.x + 7, face.y + 9, 138, 87), arenaThumbnails[index],
                                ScaleMode.ScaleToFit);
                GUI.color = previous;
            }
            Text(R(face.x + 147, face.y + 3, 91, 99), GameCopy.Arenas[index], 17, white, true, true);
            if (selected)
                SelectionTick(new Vector2(face.x + 17, face.y + 18));
            if (pressed)
            {
                arena = index;
                if (page == Page.Enemies)
                    ShowEnemy();
            }
        }
        Text(R(910, 551, 245, 37), L.T("match.arena_choice_won_t_affect"), 16, muted, true);
    }

    private void SelectionTick(Vector2 mark)
    {
        Plate(R(mark.x - 10, mark.y - 10, 20, 20), ink, 10);
        Beam(mark + new Vector2(-5, -1), mark + new Vector2(-1, 3), 2.5f, gold);
        Beam(mark + new Vector2(-1, 3), mark + new Vector2(5, -4), 2.5f, gold);
    }

    public static int NextBattleSpeed(int current) => current < 3 ? current + 1 : 1;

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
            Text(R(520, 31, 160, 60), L.F("lab.s", elapsed), 30, white, true, true);
            GUI.matrix = resting;
        }

        if (finishing && finishAge >= .24f)
        {
            var resting = GUI.matrix;
            float age = finishAge - .24f;
            float arrive = Mathf.SmoothStep(0, 1, age / .24f);
            float settle = latest.Outcome > 0 ? Mathf.SmoothStep(0, 1, (finishAge - .97f) / .78f) : 0;
            float scale = Mathf.Lerp(.68f, 1, settle);
            float x = Mathf.Lerp(600, 842, Mathf.Sqrt(settle));
            float y = Mathf.Lerp(928 - 179 * arrive, 127, settle);
            GUI.matrix *= Matrix4x4.TRS(new Vector3(x - 842 * scale, y - 127 * scale, 0), Quaternion.identity,
                                        new Vector3(scale, scale, 1));
            AwardBoard(age);
            GUI.matrix = resting;
        }
        else if (!finishing)
        {
            bool openingComplete = openingAge >= OpeningDuration;
            if (battlePlayback.SkipPending)
            {
                Plate(R(345, 312, 510, 221), new Color32(19, 27, 40, 247), 16, enamel);
                Text(R(375, 330, 450, 70), L.T("match.confirm_skip"), 27, white, true, true);
                if (Button(R(381, 443, 199, 61), L.T("presets.cancel"), null, 23))
                    battlePlayback.CancelSkip();
                if (Button(R(604, 443, 215, 61), L.T("match.go_to_results"), gold, 23) &&
                    battlePlayback.ConfirmSkip(openingComplete, elapsed, finishing))
                    FinishBattle();
            }
            else
            {
                if (Button(R(28, 752, 237, 70), L.F("match.x_speed", speed), speed > 1 ? gold : slate, 23,
                           symbol: speed == 1 ? ButtonIcon.NormalSpeed : ButtonIcon.FastSpeed))
                    speed = NextBattleSpeed(speed);
                // ひとり・再戦・ローカルで使う右下の開始位置と、結果への操作を分離する。
                if (BattlePlayback.CanSkip(openingComplete, elapsed, finishing) &&
                    Button(R(286, 752, 280, 70), L.T("match.skip_to_results"), null, 22,
                           symbol: ButtonIcon.Skip))
                    battlePlayback.RequestSkip(openingComplete, elapsed, finishing);
            }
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
        OpeningName(28 - 475 * slide, 74, networkBattle ? player.Name : L.T("lobby.you"), orange, opacity, 1,
                    age);
        OpeningName(722 + 475 * slide, 74, latest.DisplayName, aqua, opacity, -1, age);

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
        bool left = direction > 0;
        GUI.DrawTextureWithTexCoords(R(x, y, 450, 100), lineup, R(0, left ? .5f : 0, 1, .5f));
        float size = 66 + 6 * Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - .17f) / .18f));
        float center = x + (left ? 56 : 394);
        var face = R(center - size / 2, y + 49 - size / 2, size, size);
        if (left || MirrorFight)
            Head(face, left ? player.Outfit : recordedPeerOutfit);
        else
            Portrait(face, latest.Enemy + 1);
        GUI.color = previous;
        Text(R(x + (left ? 111 : 65), y + 11, 274, 69), name, 31,
             new Color(white.r, white.g, white.b, opacity), true, true);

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
        float y = page == Page.Replay ? 8 : 28;
        CombatSide(R(28, y, 450, 155), index, clock, true);
        CombatSide(R(722, y, 450, 155), index, clock, false);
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
        Rect portrait = R(portraitX, area.y + 16, 88, 123);
        gauges ??= Resources.Load<Texture2D>("Gauges");
        var tint = GUI.color;
        GUI.color *= steelTint;
        GUI.DrawTextureWithTexCoords(area, gauges, R(0, left ? .5f : 0, 1, .5f));
        GUI.color = tint;
        MatchPortrait(portrait, left, team, framed: false);
        Text(R(textX, area.y + 6, 176, 42), left ? L.T("lobby.you") : latest.DisplayName, 24, white, false,
             true);
        Text(R(textX + 177, area.y + 9, 144, 34), $"HP {hp:0.#}/{max:0.#}", 21, team, true, true);
        HealthTrack(R(textX, area.y + 49, 321, 18), hp, max, trail,
                    Color.Lerp(team, white, change > 0 ? reaction * .55f : 0));

        Color actionFace = Color.Lerp(slate, team, .28f + actionLight * .58f);
        Plate(R(textX, area.y + 75, 40, 40), actionFace, 9, graphite);
        string actionName;
        bool enemyMove =
            !MirrorFight && !left &&
            (action == BattleAction.Ability || action == BattleAction.Wait && frame.EnemyAttacks.Count > 0);
        if (enemyMove)
        {
            EnemyMoveIcon(R(textX - 5, area.y + 70, 50, 50), latest.Enemy);
            actionName = GameCopy.EnemyMoves[latest.Enemy].Name;
        }
        else if (action == BattleAction.Attack)
        {
            var element = playerFrame ? frame.PlayerElement : frame.EnemyElement;
            ElementMark(R(textX - 5, area.y + 70, 50, 50), element);
            actionName = GameCopy.Element(element) + L.T("match.shot");
        }
        else
        {
            ActionMark(textX + 20, area.y + 95, action);
            actionName = GameCopy.Action(action);
        }
        Text(R(textX + 48, area.y + 71, 272, 46), actionName, 22, white, false, true);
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

        Text(R(textX, area.y + 116, 100, 26), L.T("match.energy"), 19, white);
        Color battery = energy <= 2 ? gold : team;
        for (int pip = 0; pip < BattleSimulation.MaxAmmo; pip++)
            Plate(R(textX + 102 + pip * 11 + (pip / 3) * 4, area.y + 121, 9, 16),
                  pip < energy ? battery : ink, 3, graphite);
        Text(R(textX + 247, area.y + 114, 70, 30), $"{energy}/{BattleSimulation.MaxAmmo}", 21, battery, true,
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
        bool playerHead = left || MirrorFight;
        float size = framed ? Mathf.Min(area.width, area.height) : playerHead ? 95 : 82;
        float y = area.center.y - (framed ? 0 : 10);
        var face = R(area.center.x - size / 2, y - size / 2, size, size);
        if (playerHead)
            Head(face, left ? player.Outfit : recordedPeerOutfit);
        else
            Portrait(face, latest.Enemy + 1);
        if (framed)
            Plate(R(area.x + 12, area.yMax - 8, area.width - 24, 3), team, 1.5f);
    }

    private void HealthTrack(Rect track, float hp, float max, float trail, Color team)
    {
        Plate(track, ink, 6);
        // 小数のHPが残っているときも、0と見分けられる端を残す。
        float filled = hp > 0 ? Mathf.Max(3, track.width * Mathf.Clamp01(hp / max)) : 0;
        if (trail > hp)
            Plate(R(track.x, track.y, track.width * Mathf.Clamp01(trail / max), track.height), coral, 6);
        Plate(R(track.x, track.y, filled, track.height), team, 6, enamel);
        for (int quarter = 1; quarter <= 3; quarter++)
            Plate(R(track.x + track.width * quarter / 4 - 1, track.y, 2, track.height),
                  new Color(.01f, .04f, .12f, .46f), 1);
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

    private Color AwardBoard(float age)
    {
        bool won = latest.Outcome > 0;
        Color accent = won ? gold : latest.Outcome < 0 ? coral : white;
        float pop = Mathf.Sin(Mathf.Clamp01(age / .44f) * Mathf.PI) * 9;

        if (Event.current.type == EventType.Repaint)
            GUI.DrawTextureWithTexCoords(R(525, 48, 634, 158), finishBoard,
                                         R(0, (latest.Outcome + 1) / 3f, 1, 1f / 3));
        Text(R(585, 61, 201, 34), L.T("match.battle_results"), 21, white, true, true);
        Text(R(580, 96, 212, 96), Outcome(latest.Outcome), latest.Outcome == 0 ? 46 : 62, accent, true, true);
        if (won)
        {
            if (Event.current.type == EventType.Repaint)
            {
                int pose = Mathf.Min(15, Mathf.FloorToInt(age * 24f));
                float size = 223 * Mathf.SmoothStep(.48f, 1, age / .21f) + 1.75f * pop;
                var frame = R(pose % 4 * .25f, (3 - pose / 4) * .25f, .25f, .25f);
                GUI.DrawTextureWithTexCoords(R(996 - size / 2, 122 - pop - size / 2, size, size), cup, frame);
            }
        }
        else
        {
            var face = R(935, 64 - pop, 119, 119);
            Plate(face, Color.Lerp(ink, accent, .22f), 12, graphite);
            if (MirrorFight)
                Head(face, recordedPeerOutfit);
            else
                Portrait(face, latest.Enemy + 1);
            if (Event.current.type == EventType.Repaint)
            {
                crest ??= Resources.Load<Texture2D>("Crest");
                GUI.DrawTexture(R(face.center.x - 154, face.center.y - 77, 308, 154), crest);
            }
        }

        return accent;
    }

    private void Result()
    {
        Panel(R(512, 42, 660, 655));
        float age = Time.unscaledTime - entered;
        Color accent = AwardBoard(finishing && latest.Outcome > 0 ? age + FinishDuration : age);
        Plate(R(534, 214, 616, 209), ink, 15);
        Text(R(552, 218, 300, 43), L.T("combat.hp_left"), 24, white, false, true);
        Text(R(859, 218, 271, 43), L.F("match.battle_time_s", latest.Time), 24, accent, true, true);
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
            3 => L.T("match.all_shots_and_melee_attacks"),
            4 => L.F("match.hits_attacks_blocks_count_as", stats.Hits, stats.Attacks),
            5 => stats.IncomingAttacks > 0 ? L.F("match.dodges", stats.IncomingAttacks, stats.Dodges)
                                           : L.T("match.no_attacks"),
            6 => L.T("match.hp_you_got_back_by"),
            7 => L.T("match.times_you_ran_out_of"),
            _ when!MirrorFight &&latest.Outcome <
                0 => GameCopy.EnemyMoves[latest.Enemy].Hint,
            _ when!networkBattle &&!randomSeed &&notebook.Entries.Count ==
                1 => L.T("match.change_one_setting_for_your"),
            _ => L.T("match.tap_a_stat_to_see")
        };
        Text(R(539, 550, 606, 49), fact, 20, muted, true);
        if (Button(R(534, 601, 616, 73), L.T("match.replay"), white, 26, symbol: ButtonIcon.Play))
        {
            Go(Page.Replay);
            return;
        }

        if (ShowResultComparison)
            ResultComparison(notebook.Entries[ComparisonIndex]);

        bool compare = ComparisonIndex < notebook.Entries.Count;
        string compareLabel = resultReferenceNumber > 0 ? L.F("match.compare_with_log", resultReferenceNumber)
                              : compare                 ? L.T("match.compare_with_last_log")
                                                        : L.T("batch.battle_log");
        if (Button(R(28, 723, networkBattle ? 566 : 350, 94), compareLabel, null, 25,
                   symbol: ButtonIcon.Notebook))
        {
            firstRecord = notebook.Entries.IndexOf(latest);
            secondRecord = compare ? ComparisonIndex : Mathf.Max(0, firstRecord - 1);
            historyOffset = firstRecord / 5 * 5;
            historyChangesOnly = compare;
            largeSettings = false;
            if (resultMetric >= 3)
                historyMetric = resultMetric;
            Go(Page.History);
            return;
        }
        if (!networkBattle &&
            Button(R(396, 723, 350, 94), L.T("dqn.design"), orange, 25, symbol: ButtonIcon.Settings))
            Go(Page.Learning);

        if (Button(networkBattle ? R(606, 723, 566, 94) : R(764, 723, 408, 94),
                   L.T(networkBattle ? "match.back_to_room" : "match.rematch"), networkBattle ? orange : null,
                   28))
        {
            if (networkBattle)
                Go(Page.Multiplayer);
            else
            {
                enemy = latest.Enemy;
                arena = latest.Arena;
                int seed = randomSeed ? SoloSeed(enemy) : latest.Seed;
                var setup = latest.Settings;
                var opponent = latest.OpponentSettings;
                if (latest.HasOpponentSettings)
                    StartBattle(BattleSimulation.Run(setup, opponent, seed), latest.Opponent, seed,
                                leftSettings: setup, opponentSettings: opponent);
                else if (!setup.SamePolicy(player.Settings))
                    StartBattle(BattleSimulation.Run(setup, latest.Enemy, seed), latest.DisplayName, seed,
                                leftSettings: setup);
                else
                    StartSolo(seed);
            }
        }
    }

    private void ResultComparison(Record previous)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Panel(R(28, 519, 460, 178));
        bool current = CurrentEnemy(previous);
        bool sameOpponent = current && previous.Enemy == latest.Enemy;
        Text(R(46, 531, 213, 47),
             L.T("match.opp") + (sameOpponent ? L.T("match.same") : L.T("match.different")), 16,
             sameOpponent ? white : gold, true, true);
        Rect previousTag = R(267, 541, 87, 31);
        Rect currentTag = R(384, 541, 87, 31);
        Plate(previousTag, aqua, 7, enamel);
        Plate(currentTag, orange, 7, enamel);
        Text(previousTag, resultReferenceNumber > 0 ? $"B #{resultReferenceNumber}" : L.T("match.b_before"),
             18, ink, true, true);
        Text(currentTag, L.T("match.a_now"), 18, ink, true, true);
        ResultComparisonArrow(556);

        var (changed, changedName, previousValue, currentValue) =
            GameCopy.FirstChange(previous.Settings, latest.Settings);

        Plate(R(42, 583, 432, 46), ink, 8);
        if (changed == 0)
            Text(R(48, 583, 418, 46), L.T("match.same_settings"), 19, white, false, true);
        else
        {
            Text(R(48, 583, 215, changed == 1 ? 46 : 27), changedName, 17, white, false, true);
            if (changed > 1)
                Text(R(48, 607, 215, 20), L.F("match.more", changed - 1), 15, muted, false, true);
            ResultComparisonValues(583, previousValue, currentValue);
        }

        string metricName;
        if (resultMetric >= 3)
        {
            metricName = GameCopy.Metrics[resultMetric];
            string unit = resultMetric == 6                        ? " HP"
                          : resultMetric == 3 || resultMetric == 7 ? L.T("combat.x")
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
            metricName = (playerHp ? L.T("lobby.you") : L.T("batch.opponent")) + L.T("match.hp_left");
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
        string number = HistoryMetric(latest, metric);
        const int valueWidth = 63;
        StatIcon(R(content.x + 4, content.center.y - 16, 32, 32), metric);
        Text(R(content.x + 38, content.center.y - 17, content.width - valueWidth - 45, 34),
             GameCopy.Metrics[metric], L.English ? 18 : 20, text, false, true);
        Text(R(content.xMax - valueWidth - 5, content.y, valueWidth, content.height), number, 25, text, true,
             true);
    }

    private void ResultHealth(Rect area, bool left, float hp, float max)
    {
        Color team = left ? orange : aqua;
        Plate(area, Color.Lerp(ink, team, .12f), 10);
        MatchPortrait(R(area.x + 5, area.y + 5, 58, 57), left, team);
        Text(R(area.x + 77, area.y + 2, 306, 35), left ? L.T("lobby.you") : latest.DisplayName, 22, white,
             false, true);
        HealthTrack(R(area.x + 77, area.y + 43, 376, 13), hp, max, hp, team);
        Text(R(area.x + 467, area.y + 8, 116, 48), $"{hp:0.#}/{max:0.#}", 25, team, true, true);
    }
}
}
