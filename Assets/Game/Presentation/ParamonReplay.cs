using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private static readonly Color replayHeal = new Color32(196, 238, 101, 255);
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
        Stage.Display(result.Frames, 0, localSecond, 0, true);
    }

    private void AdvanceReplay()
    {
        if (!replayPlaying)
            return;

        replayTime = Mathf.Min(result.Duration, replayTime + Time.unscaledDeltaTime * .5f);
        int last = result.Frames.Count - 1;
        while (replayIndex < last && result.Frames[replayIndex + 1].Time <= replayTime)
            replayIndex++;
        Stage.Display(result.Frames, replayIndex, localSecond, replayTime, false);
        if (replayIndex == last)
            replayPlaying = false;
    }

    private void SeekReplay(int index)
    {
        float time = result.Frames[index].Time;
        if (index != replayIndex || replayTime != time)
            Stage.Display(result.Frames, index, localSecond, time, true);
        replayIndex = index;
        replayTime = time;
    }

    private void Replay()
    {
        CombatHud(replayIndex, replayTime);
        Panel(R(491, 28, 218, 67));
        Text(R(500, 30, 200, 30), "バトルをふりかえる", 20, white, true, true);
        Text(R(494, 57, 212, 34), $"{replayTime:0.0} / {result.Duration:0.0}［秒{{びょう}}］", 20, gold, true,
             true);
        if (Button(R(491, 104, 218, 52), "〈 ［結果{けっか}］へ", null, 21))
        {
            replayPlaying = false;
            Go(Page.Result);
            return;
        }

        Rect replayPanel = R(28, 565, 1144, 255);
        Panel(replayPanel);
        ReplayHpChanges(replayPanel);
        Text(R(52, 571, 173, 43), "HPの［変化{へんか}］", 23, white, false, true);
        Plate(R(238, 590, 24, 7), orange, 3);
        Text(R(269, 571, 90, 43), "じぶん", 19, white);
        Plate(R(368, 590, 24, 7), aqua, 3);
        Text(R(399, 571, 111, 43), "［相手{あいて}］", 19, white);
        Text(R(526, 571, 155, 43), "− ダメージ", 19, coral, false, true);
        Text(R(687, 571, 147, 43), "+ ［回復{かいふく}］", 19, replayHeal, false, true);
        Rect seekHint = R(835, 576, 303, 34);
        Plate(seekHint, ink, 8);
        Text(seekHint, "なぞって［時間{じかん}］を［移動{いどう}］", 20, white, true, true);

        ReplayChart(R(107, 619, 1029, 74));

        int last = result.Frames.Count - 1;
        if (Button(R(52, 748, 344, 57), "〈 ［前{まえ}］のできごと", null, 21, replayIndex > 0))
            JumpReplay(-1);
        if (Button(R(428, 748, 344, 57),
                   replayPlaying ? "Ⅱ  ［一時停止{いちじていし}］" : "▶  0.5×で［再生{さいせい}］", orange,
                   23))
        {
            if (replayIndex == last)
                SeekReplay(0);
            replayPlaying = !replayPlaying;
        }
        if (Button(R(804, 748, 344, 57), "［次{つぎ}］のできごと 〉", null, 21, replayIndex < last))
            JumpReplay(1);
    }

    private float ReplayHp(BattleFrame frame, bool left) => FrameHp(frame, left != localSecond);

    private void ReplayHpChanges(Rect panelArea)
    {
        if (Event.current.type != EventType.Repaint || replayIndex == 0)
            return;

        var frame = result.Frames[replayIndex];
        var previous = result.Frames[replayIndex - 1];
        float localChange = ReplayHp(frame, true) - ReplayHp(previous, true);
        float opponentChange = ReplayHp(frame, false) - ReplayHp(previous, false);
        bool localChanged = Mathf.Abs(localChange) >= .05f;
        bool opponentChanged = Mathf.Abs(opponentChange) >= .05f;
        if (!localChanged && !opponentChanged)
            return;

        const float labelWidth = 150;
        float width = 52 + (localChanged && opponentChanged ? 2 : 1) * labelWidth;
        Rect caption = R(panelArea.center.x - width / 2, panelArea.y - 35, width, 37);
        Plate(caption, ink, 8);
        Text(R(caption.x + 4, caption.y, 44, caption.height), "HP", 18, muted, true, true);
        float x = caption.x + 52;
        for (int side = 0; side < 2; side++)
        {
            bool left = side == 0;
            if (left ? !localChanged : !opponentChanged)
                continue;
            float change = left ? localChange : opponentChange;
            string name = left ? "じぶん" : "［相手{あいて}］";
            Plate(R(x, caption.center.y - 5, 4, 10), left ? orange : aqua, 2);
            Text(R(x + 12, caption.y, 132, caption.height), name + " " + change.ToString("+0.#;−0.#"), 20,
                 change > 0 ? replayHeal : coral, false, true);
            x += labelWidth;
        }
    }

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
                Plate(R(x - 6, chart.yMax + 14, 12, 4), replayHeal, 2);
                Plate(R(x - 2, chart.yMax + 10, 4, 12), replayHeal, 2);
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
