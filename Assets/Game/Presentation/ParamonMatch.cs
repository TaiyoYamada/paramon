using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private Texture2D[] arenaThumbnails;
    private static readonly Color32[] EnemyTints = {
        new Color32(105, 99, 151, 255), new Color32(52, 112, 143, 255), new Color32(166, 70, 61, 255),
        new Color32(62, 116, 76, 255),  new Color32(121, 111, 66, 255), new Color32(112, 69, 130, 255),
        new Color32(40, 113, 126, 255), new Color32(63, 105, 163, 255), new Color32(132, 82, 56, 255),
        new Color32(107, 69, 153, 255)
    };

    private void Enemies()
    {
        Panel(R(28, 119, 302, 609));
        Text(R(48, 132, 262, 41), "［相手{あいて}］のタイプ", 23, white, false, true);
        for (int model = 0; model < GameCopy.Models.Length; model++)
        {
            Rect tile = R(44 + model % 2 * 137, 177 + model / 2 * 107, 129, 100);
            bool selected = enemy / GameCopy.Styles.Length == model;
            Plate(R(tile.x, tile.y + 4, tile.width, tile.height), ink, 14);
            Plate(tile, selected ? orange : new Color32(46, 54, 68, 255), 14);
            var backdrop = R(tile.x + 4, tile.y + 4, tile.width - 8, 60);
            Color tint = EnemyTints[model];
            Plate(backdrop, tint, 11, graphite);
            Plate(R(backdrop.x + 32, backdrop.y + 5, backdrop.width - 64, 55), Color.Lerp(tint, white, .22f),
                  25);
            Portrait(R(tile.x + 18, tile.y + 2, 93, 63), model + 1);
            if (selected)
            {
                var mark = new Vector2(tile.xMax - 19, tile.y + 18);
                Plate(R(mark.x - 10, mark.y - 10, 20, 20), gold, 10);
                Beam(mark + new Vector2(-4, 0), mark + new Vector2(-1, 3), 2.5f, ink);
                Beam(mark + new Vector2(-1, 3), mark + new Vector2(5, -4), 2.5f, ink);
            }
            Text(R(tile.x + 4, tile.y + 65, tile.width - 8, 34), GameCopy.Models[model], 17,
                 selected ? ink : white, true, true);
            if (Press(tile))
            {
                enemy = model * GameCopy.Styles.Length + enemy % GameCopy.Styles.Length;
                ShowEnemy();
            }
        }

        ArenaPicker();
        Panel(R(348, 474, 824, 254));
        int selectedModel = enemy / GameCopy.Styles.Length;
        int selectedStyle = enemy % GameCopy.Styles.Length;
        Text(R(371, 485, 484, 52), GameCopy.Models[selectedModel], 32, white, false, true);
        for (int style = 0; style < GameCopy.Styles.Length; style++)
        {
            if (Button(R(371 + style * 156, 544, 147, 52), GameCopy.Styles[style],
                       selectedStyle == style ? orange : null, 21))
            {
                enemy = selectedModel * GameCopy.Styles.Length + style;
                ShowEnemy();
            }
        }
        Text(R(374, 600, 769, 41), GameCopy.Traits[selectedStyle], 23);
        Text(R(374, 644, 765, 70), GameCopy.Abilities[selectedModel], 20, muted);

        if (Button(R(28, 746, 302, 72), "まとめて［対戦{たいせん}］", null, 24))
        {
            batchModel = selectedModel;
            batchEnemies[enemy] = true;
            Go(Page.Batch);
        }
        if (Button(R(348, 746, 359, 72), randomSeed ? "ばらばらにはじめる" : "［同{おな}］じはじまり", null,
                   23))
            randomSeed = !randomSeed;
        if (Button(R(726, 742, 446, 76), "バトル［開始{かいし}］", orange, 28))
            StartSolo(SoloSeed(enemy));
    }

    private void ArenaPicker()
    {
        arenaThumbnails ??= new[] { Resources.Load<Texture2D>("Grassland"),
                                    Resources.Load<Texture2D>("Ruins"), Resources.Load<Texture2D>("Falls") };
        Panel(R(895, 126, 275, 340));
        Text(R(913, 138, 239, 42), "バトルする［場所{ばしょ}］", 23, white, false, true);
        for (int index = 0; index < GameCopy.Arenas.Length; index++)
        {
            Rect card = R(911, 181 + index * 92, 243, 83);
            bool selected = arena == index;
            Plate(card, selected ? orange : new Color32(54, 56, 59, 255), 11);
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(R(card.x + 4, card.y + 4, 235, 62), arenaThumbnails[index],
                                ScaleMode.ScaleAndCrop);
            Color labelColor = selected ? orange : ink;
            Plate(R(card.x + 4, card.y + 44, 235, 35), labelColor, 7);
            if (selected)
            {
                Plate(R(card.xMax - 33, card.y + 9, 24, 24), ink, 12);
                Plate(R(card.xMax - 27, card.y + 15, 12, 12), orange, 6);
            }
            Text(R(card.x + 8, card.y + 44, 227, 36), GameCopy.Arenas[index], 19, selected ? ink : white,
                 true, true);
            if (Press(card))
            {
                arena = index;
                if (page == Page.Enemies)
                    ShowEnemy();
            }
        }
    }

    private void Meter(Rect area, string label, float hp, float max, Color color, int model, bool enemySide)
    {
        float trail = hp;
        float flash = 0;
        bool opponentFrame = enemySide != localSecond;
        for (int index = frameIndex; index >= 0; index--)
        {
            var previous = result.Frames[index];
            float age = elapsed - previous.Time;
            if (age > .45f)
                break;
            float previousHp = opponentFrame ? previous.EnemyHp : previous.PlayerHp;
            float retained = 1 - Mathf.SmoothStep(0, 1, age / .45f);
            trail = Mathf.Max(trail, Mathf.Lerp(hp, previousHp, retained));
            if (opponentFrame ? previous.EnemyHit : previous.PlayerHit)
                flash = Mathf.Max(flash, 1 - Mathf.Clamp01(age / .25f));
        }

        Panel(area);
        Plate(R(area.x + 8, area.y + 8, 86, 86), ink, 13);
        var face = R(area.x + 9, area.y + 8, 84, 84);
        if (model == 0)
            Head(face, enemySide ? recordedPeerOutfit : player.Outfit);
        else
            Portrait(face, model);
        float left = area.x + 105;
        float width = area.width - 120;
        Text(R(left, area.y + 7, width, 43), label, 23, white, false, true);
        Plate(R(left, area.y + 54, width, 17), ink, 8);
        if (trail > hp)
            Plate(R(left, area.y + 54, width * Mathf.Clamp01(trail / max), 17), coral, 7);
        if (hp > 0)
            Plate(R(left, area.y + 54, width * Mathf.Clamp01(hp / max), 17), Color.Lerp(color, white, flash),
                  7);
        Text(R(left, area.y + 73, width, 23), $"HP  {hp:0.#} / {max:0.#}", 17, color, false, true);
    }

    private void Battle()
    {
        var frame = result.Frames[frameIndex];
        float leftHp = localSecond ? frame.EnemyHp : frame.PlayerHp;
        float rightHp = localSecond ? frame.PlayerHp : frame.EnemyHp;
        var leftAction = localSecond ? frame.EnemyAction : frame.PlayerAction;
        var rightAction = localSecond ? frame.PlayerAction : frame.EnemyAction;
        Meter(R(28, 27, 430, 104), "じぶん", leftHp, localSecond ? result.EnemyMaxHp : result.PlayerMaxHp,
              orange, 0, false);
        Meter(R(742, 27, 430, 104), latest.Opponent, rightHp,
              localSecond ? result.PlayerMaxHp : result.EnemyMaxHp, aqua,
              networkBattle ? 0 : enemy / GameCopy.Styles.Length + 1, true);
        Panel(R(508, 27, 184, 82));
        Text(R(517, 35, 166, 61), $"{elapsed:0.0}" + "［秒{びょう}］", 31, white, true, true);

        ActionHud(R(28, 687, 430, 131), leftAction, localSecond ? frame.EnemyAmmo : frame.Ammo, orange);
        ActionHud(R(742, 687, 430, 131), rightAction, localSecond ? frame.Ammo : frame.EnemyAmmo, aqua);

        if (finishing)
        {
            Panel(R(491, 728, 218, 76));
            Text(R(498, 730, 204, 68), Outcome(latest.Outcome), 36, OutcomeColor(latest.Outcome), true, true);
        }
        else
        {
            if (Button(R(491, 706, 218, 45), $"×{speed} スピード", null, 20))
                speed = speed == 1 ? 2 : 1;
            if (Button(R(491, 761, 218, 52), "［結果{けっか}］へスキップ", null, 20))
                FinishBattle();
        }
    }

    private void ActionHud(Rect area, BattleAction action, int energy, Color color)
    {
        Panel(area);
        Plate(R(area.x + 14, area.y + 16, 57, 57), color, 13);
        ActionMark(area.x + 42, area.y + 44, action);
        Text(R(area.x + 86, area.y + 14, area.width - 104, 58), GameCopy.Action(action), 26, white, false,
             true);
        Text(R(area.x + 16, area.y + 84, 109, 35), "エネルギー", 17, muted);

        float width = (area.width - 203) / BattleSimulation.MaxAmmo;
        for (int index = 0; index < BattleSimulation.MaxAmmo; index++)
            Plate(R(area.x + 121 + index * width, area.y + 93, width - 3, 14), index < energy ? color : ink,
                  3);
        Text(R(area.xMax - 78, area.y + 84, 62, 35), $"{energy:00}/{BattleSimulation.MaxAmmo}", 17, color,
             true, true);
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
        MoveIcon(R(x - 34, y - 34, 68, 68), tile);
    }

    private void Result()
    {
        bool won = latest.Outcome > 0;
        var accent = won ? gold : latest.Outcome < 0 ? coral : white;
        float age = Time.unscaledTime - entered;
        Panel(R(512, 42, 660, 642));
        float pop = Mathf.Sin(Mathf.Clamp01(age / .44f) * Mathf.PI) * 12;
        Text(R(542, 63, 340, 50), "バトルの［結果{けっか}］", 25, muted, false, true);
        Text(R(541, 109 - pop, 370, 122), Outcome(latest.Outcome), 76, accent, false, true);
        if (won)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(R(910, 42 - pop, 204, 204), cup, ScaleMode.ScaleToFit);
        }
        else if (networkBattle)
            Head(R(932, 64, 162, 162), recordedPeerOutfit);
        else
            Portrait(R(932, 64, 162, 162), latest.Enemy / GameCopy.Styles.Length + 1);

        Plate(R(539, 243, 605, 179), ink, 15);
        Text(R(563, 250, 319, 51), "［残{のこ}］りHP", 23, muted, false, true);
        Text(R(922, 250, 205, 51), latest.Time.ToString("0.0") + "［秒{びょう}］", 24, white, true, true);
        ResultHealth(302, "じぶん", latest.PlayerHp, orange);
        ResultHealth(355, latest.Opponent, latest.OpponentHp, aqua);

        Text(R(544, 436, 317, 61),
             GameCopy.Metrics[resultMetric] + "  " +
                 GameCopy.MetricValue(resultMetric, latest.Metrics[resultMetric]),
             25, white, false, true);
        if (Button(R(873, 436, 268, 60), "［別{べつ}］の［数{かず}］を［見{み}］る", null, 21))
            resultMetric = resultMetric == GameCopy.Metrics.Length - 1 ? 3 : resultMetric + 1;
        Text(R(543, 500, 601, 73),
             resultMetric == 5 ? GameCopy.DodgeRateHelp
                               : "［対戦成績{たいせんせいせき}］に［保存{ほぞん}］したよ。",
             21, muted);
        if (Button(R(540, 579, 603, 76), "バトルをふりかえる", white, 27))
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

    private void ResultHealth(float y, string label, float hp, Color tint)
    {
        Text(R(563, y, 249, 47), label, 21, tint, false, true);
        Plate(R(819, y + 17, 211, 15), slate, 7);
        Plate(R(819, y + 17, 211 * hp / BattleSimulation.MaxHp, 15), tint, 7);
        Text(R(1042, y, 80, 47), hp.ToString("0.#"), 26, tint, true, true);
    }
}
}
