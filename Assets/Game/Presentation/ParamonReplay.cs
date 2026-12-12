using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private int replayIndex;
    private float replayTime;
    private bool replayPlaying;

    private void BeginReplay()
    {
        replayIndex = 0;
        replayTime = 0;
        replayPlaying = false;
        Stage.Show(0, latest.Multiplayer ? 0 : latest.Enemy + 1, player.Outfit, recordedPeerOutfit,
                   latest.Arena, replay: true);
        Stage.Review(result.Frames[0], localSecond, 0, true);
    }

    private void AdvanceReplay()
    {
        if (!replayPlaying)
            return;

        replayTime = Mathf.Min(result.Duration, replayTime + Time.unscaledDeltaTime * .5f);
        int last = result.Frames.Count - 1;
        while (replayIndex < last && result.Frames[replayIndex + 1].Time <= replayTime)
            replayIndex++;
        Stage.Review(result.Frames[replayIndex], localSecond, replayTime, false);
        if (replayIndex == last)
            replayPlaying = false;
    }

    private void SeekReplay(int index)
    {
        if (index != replayIndex)
        {
            replayIndex = index;
            Stage.Review(result.Frames[index], localSecond, result.Frames[index].Time, true);
        }
        replayTime = result.Frames[index].Time;
    }

    private void Replay()
    {
        var frame = result.Frames[replayIndex];
        var previous = result.Frames[Mathf.Max(0, replayIndex - 1)];
        float leftDelta = ReplayHp(frame, true) - ReplayHp(previous, true);
        float rightDelta = ReplayHp(frame, false) - ReplayHp(previous, false);
        ReplayStatus(R(28, 29, 430, 156), frame, true, "じぶん", leftDelta, orange);
        ReplayStatus(R(742, 29, 430, 156), frame, false, latest.Opponent, rightDelta, aqua);

        Panel(R(478, 29, 244, 63));
        Text(R(486, 30, 228, 60), "バトルをふりかえる", 23, white, true, true);
        if (Button(R(497, 108, 206, 51), "〈 ［結果{けっか}］へ", null, 21))
        {
            replayPlaying = false;
            Go(Page.Result);
            return;
        }

        Panel(R(28, 548, 1144, 272));
        Text(R(52, 552, 286, 43), "HPの［変化{へんか}］", 23, white, false, true);
        Plate(R(238, 571, 24, 7), orange, 3);
        Text(R(269, 552, 90, 43), "じぶん", 19, muted);
        Plate(R(368, 571, 24, 7), aqua, 3);
        Text(R(399, 552, 111, 43), "［相手{あいて}］", 19, muted);
        Text(R(526, 552, 155, 43), "− ダメージ", 19, coral, false, true);
        Text(R(687, 552, 147, 43), "+ ［回復{かいふく}］", 19, aqua, false, true);
        Text(R(866, 552, 278, 43), $"{frame.Time:0.0} / {result.Duration:0.0}" + "［秒{びょう}］", 23, gold,
             true, true);

        Rect chart = R(107, 607, 1029, 84);
        ReplayChart(chart);

        int last = result.Frames.Count - 1;
        if (Button(R(52, 748, 258, 53), "〈 ［前{まえ}］のできごと", null, 21, replayIndex > 0))
            JumpReplay(-1);
        if (Button(R(329, 748, 272, 53),
                   replayPlaying ? "Ⅱ  ［一時停止{いちじていし}］" : "▶  0.5×で［再生{さいせい}］", orange,
                   23))
        {
            if (replayIndex == last)
                SeekReplay(0);
            replayPlaying = !replayPlaying;
        }
        if (Button(R(620, 748, 258, 53), "［次{つぎ}］のできごと 〉", null, 21, replayIndex < last))
            JumpReplay(1);
        Text(R(895, 744, 248, 60), "グラフをなぞって\n［時間{じかん}］を［移動{いどう}］", 19, muted, true);
    }

    private void ReplayStatus(Rect area, BattleFrame frame, bool left, string label, float delta, Color color)
    {
        Panel(area);
        bool playerFrame = left != localSecond;
        var action = playerFrame ? frame.PlayerAction : frame.EnemyAction;
        int energy = playerFrame ? frame.Ammo : frame.EnemyAmmo;
        float hp = ReplayHp(frame, left);
        float max = playerFrame ? result.PlayerMaxHp : result.EnemyMaxHp;

        Text(R(area.x + 17, area.y + 5, 227, 37), label, 21, white, false, true);
        string change = Mathf.Abs(delta) < .05f ? "" : delta.ToString("+0.#;−0.#");
        Text(R(area.x + 244, area.y + 5, 171, 37), $"HP {hp:0.#}/{max:0}", 21, color, true, true);
        Rect hpTrack = R(area.x + 17, area.y + 45, area.width - 34, 12);
        Plate(hpTrack, ink, 6);
        if (hp > 0)
            Plate(R(hpTrack.x, hpTrack.y, hpTrack.width * hp / max, hpTrack.height), color, 6);

        Plate(R(area.x + 17, area.y + 71, 55, 54), color, 12);
        ActionMark(area.x + 45, area.y + 98, action);
        Text(R(area.x + 84, area.y + 62, 229, 45), GameCopy.Action(action), 23, white, false, true);
        if (change.Length > 0)
        {
            var number = R(area.x + 318, area.y + 68, 95, 37);
            Plate(number, delta > 0 ? aqua : coral, 10);
            Text(number, change, 21, ink, true, true);
        }

        Text(R(area.x + 84, area.y + 111, 107, 35), "エネルギー", 17, muted);
        for (int index = 0; index < BattleSimulation.MaxAmmo; index++)
            Plate(R(area.x + 190 + index * 13, area.y + 122, 10, 12), index < energy ? color : ink, 3);
        Text(R(area.x + 350, area.y + 110, 65, 35), $"{energy}/{BattleSimulation.MaxAmmo}", 18, color, true,
             true);
    }

    private float ReplayHp(BattleFrame frame, bool left) => left != localSecond ? frame.PlayerHp
                                                                                : frame.EnemyHp;

    private void ReplayChart(Rect chart)
    {
        Rect touch = R(chart.x - 11, chart.y - 8, chart.width + 22, chart.height + 38);
        var input = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive, touch);
        EventType action = input.GetTypeForControl(control);
        if (action == EventType.MouseDown && input.button == 0 && touch.Contains(input.mousePosition))
        {
            GUIUtility.hotControl = control;
            replayPlaying = false;
        }
        if (GUIUtility.hotControl == control &&
            (action == EventType.MouseDown || action == EventType.MouseDrag || action == EventType.MouseUp))
        {
            float second = Mathf.InverseLerp(chart.xMin, chart.xMax, input.mousePosition.x) * result.Duration;
            int index = replayIndex;
            while (index > 0 && result.Frames[index].Time > second)
                index--;
            while (index < result.Frames.Count - 1 && result.Frames[index + 1].Time <= second)
                index++;
            if (index < result.Frames.Count - 1 &&
                second - result.Frames[index].Time > result.Frames[index + 1].Time - second)
                index++;
            SeekReplay(index);
            if (action == EventType.MouseUp)
                GUIUtility.hotControl = 0;
            input.Use();
        }

        if (Event.current.type != EventType.Repaint)
            return;

        Plate(R(chart.x - 8, chart.y - 6, chart.width + 16, chart.height + 15), ink, 10);
        Color grid = new Color32(103, 111, 122, 155);
        for (int tick = 0; tick <= 2; tick++)
        {
            float y = chart.y + chart.height * tick / 2;
            Fill(R(chart.x, y, chart.width, 1), grid);
            Text(R(50, y - 12, 44, 23), $"{100 - tick * 50}", 17, muted, true);
        }
        for (int tick = 0; tick <= 4; tick++)
        {
            float x = chart.x + chart.width * tick / 4;
            Fill(R(x, chart.y, 1, chart.height), grid);
            Text(R(Mathf.Clamp(x - 38, chart.x, chart.xMax - 76), chart.yMax + 22, 76, 26),
                 (result.Duration * tick / 4).ToString("0.0"), 17, muted, true);
        }

        ReplayHpLine(chart, true, orange, 5);
        ReplayHpLine(chart, false, aqua, 3);
        for (int index = 1; index < result.Frames.Count; index++)
        {
            var moment = result.Frames[index];
            var before = result.Frames[index - 1];
            bool healed = moment.PlayerHp > before.PlayerHp || moment.EnemyHp > before.EnemyHp;
            bool hit = moment.PlayerHit || moment.EnemyHit;
            if (!hit && !healed)
                continue;
            float x = chart.x + chart.width * moment.Time / result.Duration;
            if (hit)
                Plate(R(x - 5, chart.yMax + 5, 10, 4), coral, 2);
            if (healed)
            {
                Plate(R(x - 6, chart.yMax + 14, 12, 4), aqua, 2);
                Plate(R(x - 2, chart.yMax + 10, 4, 12), aqua, 2);
            }
        }

        var frame = result.Frames[replayIndex];
        float cursor = chart.x + chart.width * frame.Time / result.Duration;
        Fill(R(cursor - 1, chart.y - 1, 2, chart.height + 16), white);
        for (int side = 0; side < 2; side++)
        {
            float hp = ReplayHp(frame, side == 0) / BattleSimulation.MaxHp;
            Plate(R(cursor - 6, chart.yMax - chart.height * hp - 6, 12, 12), white, 6);
            Plate(R(cursor - 4, chart.yMax - chart.height * hp - 4, 8, 8), side == 0 ? orange : aqua, 4);
        }
        Plate(R(cursor - 7, chart.y - 5, 14, 8), white, 4);
    }

    private void ReplayHpLine(Rect chart, bool left, Color color, float stroke)
    {
        float oldX = chart.x;
        float oldY = chart.yMax - chart.height * ReplayHp(result.Frames[0], left) / BattleSimulation.MaxHp;
        int last = result.Frames.Count - 1;
        for (int index = 1; index <= last; index++)
        {
            var frame = result.Frames[index];
            float y = chart.yMax - chart.height * ReplayHp(frame, left) / BattleSimulation.MaxHp;
            if (y == oldY && index != last)
                continue;
            float x = chart.x + chart.width * frame.Time / result.Duration;
            Fill(R(oldX, oldY - stroke / 2, x - oldX + stroke / 2, stroke), color);
            Fill(R(x - stroke / 2, Mathf.Min(oldY, y), stroke, Mathf.Abs(oldY - y)), color);
            oldX = x;
            oldY = y;
        }
    }

    private void JumpReplay(int direction)
    {
        replayPlaying = false;
        int last = result.Frames.Count - 1;
        int index = replayIndex + direction;
        for (; index > 0 && index < last; index += direction)
        {
            var current = result.Frames[index];
            var previous = result.Frames[index - 1];
            if (current.PlayerHit || current.EnemyHit || current.PlayerHp > previous.PlayerHp ||
                current.EnemyHp > previous.EnemyHp)
                break;
        }
        SeekReplay(Mathf.Clamp(index, 0, last));
    }
}
}
