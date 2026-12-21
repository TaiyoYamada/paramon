using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private static readonly Color replayHeal = new Color32(196, 238, 101, 255);
    private Texture2D replayDesk;
    private Texture2D timecode;
    private int replayIndex;
    private float replayTime;
    private bool replayPlaying;
    private bool showReplaySettings;

    private void BeginReplay()
    {
        replayIndex = 0;
        replayTime = 0;
        replayPlaying = false;
        showReplaySettings = false;
        Stage.Show(0, MirrorFight ? 0 : latest.Enemy + 1, player.Outfit, recordedPeerOutfit, latest.Arena,
                   replay: true);
        Stage.Display(result.Frames, 0, localSecond, 0, true);
    }

    private void AdvanceReplay(float targetTime)
    {
        replayTime = Mathf.Min(result.Duration, targetTime);
        int last = result.Frames.Count - 1;
        while (replayIndex < last && result.Frames[replayIndex + 1].Time <= replayTime)
            replayIndex++;
        Stage.Display(result.Frames, replayIndex, localSecond, replayTime, false);
        if (replayIndex == last)
            replayPlaying = false;
    }

    private void SeekReplay(int index)
    {
        StopEnemyMoveSound();
        float time = result.Frames[index].Time;
        if (index != replayIndex || replayTime != time)
            Stage.Display(result.Frames, index, localSecond, time, true);
        replayIndex = index;
        replayTime = time;
    }

    private void DecisionView(bool replay)
    {
        var choices = localSecond ? result.EnemyDecisions : result.Decisions;
        if (choices == null || choices.Count == 0)
            return;

        var key = R(906, 5, 266, 67);
        if (Button(key, L.T(Stage.DecisionPanel ? "visual.close" : "visual.brain"),
                   Stage.DecisionPanel ? aqua : slate, 22))
        {
            Stage.DecisionPanel = !Stage.DecisionPanel;
            if (replay && Stage.DecisionPanel)
            {
                replayPlaying = false;
                if (replayIndex < choices[0].Tick)
                    SeekReplay(choices[0].Tick);
            }
        }
        if (!Stage.DecisionPanel || Event.current.type != EventType.Repaint)
            return;
        var decision = DecisionAt(result, replay ? replayTime : elapsed, localSecond);
        if (decision == null)
            return;

        const float top = 214;
        Panel(R(830, top, 342, 315));
        Text(R(849, top + 6, 213, 38), L.F("dqn.decision", decision.Tick * .1f), 19, white, false, true);
        SelectionTick(new Vector2(1060, top + 26));
        Text(R(1073, top + 8, 80, 35), L.T("dqn.selected"), 16, gold, true, true);

        // Q値の正負を同じ目盛りで示す。選べない行動も推定値自体は残す。
        float scale = .001f;
        foreach (float q in decision.Q)
            scale = Mathf.Max(scale, Mathf.Abs(q));
        for (int i = 0; i < Dqn.ActionCount; i++)
        {
            float y = top + 48 + 31 * i;
            bool legal = (decision.Mask & (1 << i)) != 0;
            bool selected = i == (int)decision.Action;
            if (selected)
            {
                Plate(R(841, y, 320, 31), slate, 7);
                SelectionTick(new Vector2(856, y + 16));
            }
            Color tone = selected ? gold : legal ? white : steelTint;
            Text(R(871, y, 108, 31), AgentActionName(i), 16, tone, false, true);
            if (legal)
            {
                float width = 45 * decision.Q[i] / scale;
                Plate(R(979, y + 13, 92, 6), ink, 3);
                Plate(R(1025 + Mathf.Min(width, 0), y + 11, Mathf.Abs(width), 10),
                      selected    ? gold
                      : width < 0 ? coral
                                  : aqua,
                      4);
                Fill(R(1024, y + 7, 2, 17), white);
            }
            else
                Text(R(979, y, 92, 31), L.T("dqn.masked"), 14, steelTint, true, true);
            Text(R(1073, y, 85, 31), decision.Q[i].ToString("0.000"), 17, tone, true);
        }
    }

    private void Replay()
    {
        if (latest.Settings.HasBrain)
            DecisionView(true);
        else if (Button(R(906, 5, 266, 67), L.T(showReplaySettings ? "visual.close" : "notebook.settings"),
                        showReplaySettings ? aqua : slate, 22))
            showReplaySettings = !showReplaySettings;
        CombatHud(replayIndex, replayTime);
        if (showReplaySettings && Event.current.type == EventType.Repaint)
        {
            // HPの変化は直前の行動によることがある。現在の行動に関係する設定は自分の顔の下に出す。
            var frame = result.Frames[replayIndex];
            var action = localSecond ? frame.EnemyAction : frame.PlayerAction;
            int index = action switch { BattleAction.Move => 0,
                                        BattleAction.Charge => 1,
                                        BattleAction.Attack or BattleAction.Melee => 2,
                                        BattleAction.Dodge => 5,
                                        BattleAction.Guard => 6,
                                        BattleAction.Heal => 8,
                                        BattleAction.Refill => 9,
                                        _ => -1 };
            if (index >= 0 && latest.Settings.Trained)
            {
                Plate(R(33, 234, 440, 43), ink, 11);
                Text(R(43, 234, 123, 42), L.T("rl.policy"), 18, muted, true, true);
                MoveIcon(R(177, 235, 40, 40), SettingIcons[index]);
                Text(R(229, 234, 228, 42), GameCopy.Action(action), 21, gold, true, true);
            }
            else if (index >= 0)
            {
                var item = GameCopy.Settings[index];
                Plate(R(33, 234, 440, 43), ink, 11);
                Text(R(43, 234, 75, 42), L.T("notebook.settings"), 16, muted, true, true);
                MoveIcon(R(122, 235, 40, 40), SettingIcons[index]);
                Text(R(170, 234, 205, 42), item.Name, 19, white, false, true);
                Text(R(377, 234, 86, 42), item.Format(latest.Settings.GetValue(index)), 21, gold, true, true);
            }
        }
        Panel(R(491, 10, 218, 72));
        float shownTime = result.Frames[replayIndex].Time;
        Text(R(494, 19, 212, 50), L.F("replay.now_s", shownTime, result.Duration), 20, gold, true, true);
        Rect replayPanel = R(28, 565, 1144, 255);
        if (Event.current.type == EventType.Repaint)
        {
            replayDesk ??= Resources.Load<Texture2D>("ReplayDesk");
            var tint = GUI.color;
            GUI.color *= steelTint;
            GUI.DrawTexture(replayPanel, replayDesk);
            GUI.color = tint;
        }
        Text(R(52, 571, 173, 43), L.T("replay.hp_changes"), 23, white, false, true);
        Plate(R(238, 590, 24, 7), orange, 3);
        Text(R(269, 571, 90, 43), L.T("lobby.you"), 19, white);
        Plate(R(368, 590, 24, 7), aqua, 3);
        Text(R(399, 571, 111, 43), L.T("batch.opponent"), 19, white);
        Rect seekHint = R(835, 576, 303, 34);
        Plate(seekHint, ink, 8);
        Text(seekHint, L.T("replay.drag_to_skip_through_time"), 18, white, true, true);

        Rect chart = R(107, 619, 1029, 74);
        ReplayChart(chart);
        if (Event.current.type == EventType.Repaint && replayIndex > 0)
        {
            int recent = FindChange(replayIndex, -1);
            if (recent > 0)
            {
                float mark = chart.x + chart.width * result.Frames[recent].Time / result.Duration;
                Plate(R(mark - 6, chart.y - 7, 12, 12), ink, 6);
                Plate(R(mark - 4, chart.y - 5, 8, 8), gold, 4);
                ReplayHpChanges(replayPanel, recent);
            }
        }

        int last = result.Frames.Count - 1;
        if (Button(R(52, 744, 344, 65), L.T("replay.last_event"), null, 22, replayIndex > 0,
                   ButtonIcon.PreviousEvent))
            JumpReplay(-1);
        bool ended = replayIndex == last;
        string label = ended           ? L.T("lab.play_again")
                       : replayPlaying ? L.T("replay.pause")
                                       : L.T("replay.play_at_x");
        var symbol = ended ? ButtonIcon.Restart : replayPlaying ? ButtonIcon.Pause : ButtonIcon.Play;
        if (Button(R(428, 744, 344, 65), label, orange, 23, symbol: symbol))
        {
            if (replayIndex == last)
                SeekReplay(0);
            replayPlaying = !replayPlaying;
        }
        if (Button(R(804, 744, 344, 65), L.T("replay.next_event"), null, 22, !ended, ButtonIcon.NextEvent))
            JumpReplay(1);
    }

    private static Decision DecisionAt(BattleResult battle, float seconds, bool second = false)
    {
        var decisions = second ? battle.EnemyDecisions : battle.Decisions;
        if (decisions == null || decisions.Count == 0)
            return null;
        int tick = Mathf.FloorToInt(seconds * 10 + .001f);
        for (int i = decisions.Count - 1; i >= 0; i--)
        {
            if (decisions[i].Tick <= tick)
                return decisions[i];
        }
        return null;
    }

    private float ReplayHp(BattleFrame frame, bool left) => FrameHp(frame, left != localSecond);

    // 同じコマに回復と被弾が重なることがある。HPの差だけを使い、原因を推測しない。
    private (float local, float opponent) HpChange(int index)
    {
        var frame = result.Frames[index];
        var previous = result.Frames[index - 1];
        float local = ReplayHp(frame, true) - ReplayHp(previous, true);
        float opponent = ReplayHp(frame, false) - ReplayHp(previous, false);
        return (Mathf.Abs(local) < .05f ? 0 : local, Mathf.Abs(opponent) < .05f ? 0 : opponent);
    }

    private int FindChange(int index, int direction)
    {
        int last = result.Frames.Count - 1;
        while (index > 0 && index <= last)
        {
            var change = HpChange(index);
            if (change.local != 0 || change.opponent != 0)
                return index;
            index += direction;
        }
        return Mathf.Clamp(index, 0, last);
    }

    private void ReplayHpChanges(Rect panelArea, int index)
    {
        var change = HpChange(index);
        float seconds = result.Frames[index].Time;
        Rect caption = R(panelArea.center.x - 225, panelArea.y - 53, 450, 52);
        timecode ??= Resources.Load<Texture2D>("Timecode");
        var tint = GUI.color;
        GUI.color *= steelTint;
        GUI.DrawTexture(caption, timecode);
        GUI.color = tint;
        Plate(R(caption.x + 23, caption.y + 22, 9, 9), gold, 4.5f);
        Text(R(caption.x + 34, caption.y + 5, 99, 41), L.F("replay.at_s", seconds), 20, gold, true, true);

        bool both = change.local != 0 && change.opponent != 0;
        float width = both ? 144 : 290;
        float x = caption.x + 146;
        for (int side = 0; side < 2; side++)
        {
            bool left = side == 0;
            float amount = left ? change.local : change.opponent;
            if (amount == 0)
                continue;
            string name = left ? L.T("lobby.you") : L.T("batch.opponent");
            if (!both)
                name += L.T("replay.hp");
            float label = both ? 77 : 168;
            Text(R(x, caption.y + 5, label, 41), name, both ? 19 : 22, left ? orange : aqua, true, true);
            Text(R(x + label, caption.y + 6, width - label, 40), amount.ToString("+0.#;−0.#"), both ? 19 : 26,
                 amount > 0 ? replayHeal : coral, true, true);
            x += width;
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

        HpLine(chart, result, !localSecond, result.Duration, orange, 5);
        HpLine(chart, result, localSecond, result.Duration, aqua, 3);
        for (int index = 1; index < result.Frames.Count; index++)
        {
            var change = HpChange(index);
            float x = chart.x + chart.width * result.Frames[index].Time / result.Duration;
            if (change.local < 0 || change.opponent < 0)
                Plate(R(x - 5, chart.yMax + 5, 10, 4), coral, 2);
            if (change.local > 0 || change.opponent > 0)
            {
                Plate(R(x - 6, chart.yMax + 14, 12, 4), replayHeal, 2);
                Plate(R(x - 2, chart.yMax + 10, 4, 12), replayHeal, 2);
            }
        }

        var frame = result.Frames[replayIndex];
        float cursor = chart.x + chart.width * replayTime / result.Duration;
        Fill(R(cursor - 1, chart.y - 1, 2, chart.height + 16), white);
        for (int side = 0; side < 2; side++)
        {
            float hp = ReplayHp(frame, side == 0) / BattleSimulation.MaxHp;
            Plate(R(cursor - 6, chart.yMax - chart.height * hp - 6, 12, 12), white, 6);
            Plate(R(cursor - 4, chart.yMax - chart.height * hp - 4, 8, 8), side == 0 ? orange : aqua, 4);
        }
        Plate(R(cursor - 10, chart.y - 6, 20, 9), white, 4);
        Plate(R(cursor - 6, chart.y - 4, 12, 3), ink, 1.5f);
    }

    private static void HpLine(Rect chart, BattleResult match, bool playerSide, float duration, Color color,
                               float stroke)
    {
        float oldX = chart.x;
        float oldY =
            chart.yMax - chart.height * FrameHp(match.Frames[0], playerSide) / BattleSimulation.MaxHp;
        int last = match.Frames.Count - 1;
        for (int index = 1; index <= last; index++)
        {
            var frame = match.Frames[index];
            float y = chart.yMax - chart.height * FrameHp(frame, playerSide) / BattleSimulation.MaxHp;
            if (y == oldY && index != last)
                continue;
            float x = chart.x + chart.width * frame.Time / duration;
            Fill(R(oldX, oldY - stroke / 2, x - oldX + stroke / 2, stroke), color);
            Fill(R(x - stroke / 2, Mathf.Min(oldY, y), stroke, Mathf.Abs(oldY - y)), color);
            oldX = x;
            oldY = y;
        }
    }

    private void JumpReplay(int direction)
    {
        replayPlaying = false;
        SeekReplay(FindChange(replayIndex + direction, direction));
    }
}
}
