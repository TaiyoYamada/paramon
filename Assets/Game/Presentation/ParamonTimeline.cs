using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private BattleComparison timeline;
    private int timelineSetting, timelineTick;

    private static bool CanRecreate(Record record) => CurrentEnemy(record) ||
                                                      (record != null && !record.Multiplayer &&
                                                       record.Rules == BattleSimulation.RulesVersion &&
                                                       record.Version == ProfileVersion &&
                                                       record.Settings != null &&
                                                       record.HasOpponentSettings &&
                                                       record.OpponentSettings != null);

    private static BattleResult Recreate(Record record)
    {
        if (!CanRecreate(record))
            return null;
        var match = record.HasOpponentSettings
                        ? BattleSimulation.Run(record.Settings, record.OpponentSettings, record.Seed)
                        : BattleSimulation.Run(record.Settings, record.Enemy, record.Seed);
        return BattleComparison.Matches(match, record.Outcome, record.Time, record.PlayerHp,
                                        record.OpponentHp)
                   ? match
                   : null;
    }

    private void OpenTimeline(int index)
    {
        var b = Recreate(notebook.Entries[secondRecord]);
        var a = Recreate(notebook.Entries[firstRecord]);
        timeline = b != null && a != null ? new BattleComparison(b, a) : null;
        timelineSetting = index;
        timelineTick = timeline == null ? 0 : Mathf.Max(0, timeline.FirstDifference);
        Go(Page.Timeline);
    }

    private void Timeline()
    {
        if (timeline == null)
        {
            Panel(R(125, 260, 950, 311));
            Text(R(167, 307, 866, 85), L.T("timeline.mismatch"), 30, white, true, true);
            if (Button(R(380, 417, 440, 89), L.T("timeline.return"), gold, 28))
                Go(Page.History);
            return;
        }
        var records = notebook.Entries;
        var b = records[secondRecord];
        var a = records[firstRecord];
        if (timelineSetting >= 0)
        {
            var item = GameCopy.Settings[timelineSetting];
            Plate(R(521, 25, 642, 75), ink, 17);
            MoveIcon(R(535, 37, 52, 52), SettingIcons[timelineSetting]);
            Text(R(599, 32, 290, 59), item.Name, 23, white, false, true);
            Text(R(894, 32, 108, 59), item.Format(b.Settings.GetValue(timelineSetting)), 25, aqua, true,
                 true);
            Text(R(1002, 32, 34, 59), "→", 24, white, true, true);
            Text(R(1036, 32, 110, 59), item.Format(a.Settings.GetValue(timelineSetting)), 25, orange, true,
                 true);
        }

        Panel(R(28, 124, 1144, 225));
        Panel(R(28, 361, 1144, 461));
        Rect graph = R(339, 407, 778, 317);
        Rect touch = Inset(graph, -24);
        var input = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive, touch);
        var action = input.GetTypeForControl(control);
        if (action == EventType.MouseDown && input.button == 0 && touch.Contains(input.mousePosition))
            GUIUtility.hotControl = control;
        if (GUIUtility.hotControl == control &&
            (action == EventType.MouseDown || action == EventType.MouseDrag || action == EventType.MouseUp))
        {
            float fraction = Mathf.InverseLerp(graph.x, graph.xMax, input.mousePosition.x);
            timelineTick = Mathf.RoundToInt(timeline.LastIndex * fraction);
            if (action == EventType.MouseUp)
                GUIUtility.hotControl = 0;
            input.Use();
        }

        bool first = timelineTick == timeline.FirstDifference;
        string title = timeline.FirstDifference < 0 ? L.T("timeline.same")
                       : first                      ? L.T("timeline.first")
                                                    : L.T("timeline.now");
        Text(R(346, 143, 508, 55), title, 27, first ? gold : white, true, true);
        Text(R(465, 195, 270, 77), (timelineTick * .1f).ToString("0.0") + L.T("combat.s"), 44, white, true,
             true);
        if (Button(R(363, 204, 96, 68), "", enabled: timelineTick > 0, symbol: ButtonIcon.PreviousPage))
            timelineTick--;
        if (Button(R(741, 204, 96, 68), "", enabled: timelineTick < timeline.LastIndex,
                   symbol: ButtonIcon.NextPage))
            timelineTick++;
        if (timeline.FirstDifference >= 0 && !first)
        {
            if (Button(R(447, 275, 306, 58), L.T("timeline.jump"), gold, 20))
                timelineTick = timeline.FirstDifference;
        }
        else
            Text(R(355, 276, 490, 50), L.T("timeline.step"), 21, muted, true);

        HistoryFighter(R(65, 147, 255, 82), b, records.Count - secondRecord, "B", aqua, self: true);
        HistoryFighter(R(880, 147, 255, 82), a, records.Count - firstRecord, "A", orange, self: true);
        if (Event.current.type != EventType.Repaint)
            return;
        int interval = Mathf.Max(1, Mathf.CeilToInt(timeline.Duration / 5));
        int divisions = Mathf.FloorToInt(timeline.Duration / interval - .7f);
        float cursor = graph.x + graph.width * timelineTick / timeline.LastIndex;
        ShowMove(65, timeline.B);
        ShowMove(880, timeline.A);
        Track(graph.y, true, L.T("notebook.your_hp_left"));
        Track(graph.yMax - 125, false, L.T("notebook.opponent_hp_left"));
        Fill(R(cursor - 1, graph.y - 9, 2, graph.height + 19), white);
        Plate(R(cursor - 14, graph.y - 13, 28, 11), white, 5);
        Plate(R(cursor - 8, graph.y - 10, 16, 5), ink, 2);
        for (int step = 0; step <= divisions + 1; step++)
        {
            float second = step > divisions ? timeline.Duration : interval * step;
            float x = graph.x + graph.width * second / timeline.Duration;
            string time = second.ToString("0.#") + L.T("combat.s");
            Text(R(x - 61, graph.yMax + 14, 122, 44), time, 18, muted, true);
        }
        if (timelineSetting >= 0)
        {
            Portrait(R(52, 745, 51, 48), a.Enemy + 1);
            HistoryOpponentName(R(112, 741, 179, 55), a);
        }
        else
        {
            Text(R(60, 727, 31, 37), "B", 18, aqua, true);
            HistoryOpponentName(R(96, 719, 200, 53), b);
            Text(R(60, 777, 31, 37), "A", 18, orange, true);
            HistoryOpponentName(R(96, 769, 200, 53), a);
        }
        Text(R(350, 779, 762, 27), L.T("replay.drag_to_skip_through_time"), 17, muted, true);

        void ShowMove(float x, BattleResult match)
        {
            Plate(R(x, 243, 255, 79), ink, 14);
            if (timelineTick >= match.Frames.Count)
            {
                Text(R(x + 9, 250, 237, 64), L.T("timeline.ended"), 24, muted, true, true);
                return;
            }
            var move = match.Frames[timelineTick].PlayerAction;
            var decision = DecisionAt(match, match.Frames[timelineTick].Time);
            ActionMark(x + 42, 282, move);
            string label = decision == null ? GameCopy.Action(move) : AgentActionName((int)decision.Action);
            Text(R(x + 73, 250, 171, 64), label, 26, white, true, true);
        }

        void Track(float top, bool self, string heading)
        {
            Rect area = R(graph.x, top, graph.width, 125);
            Plate(Inset(area, -17), ink, 14);
            Text(R(65, top - 20, 194, 48), heading, 21, white, false, true);
            for (int i = 0; i <= 2; i++)
            {
                float y = area.y + area.height * i / 2;
                Fill(R(area.x, y, area.width, 1), slate);
                Text(R(256, y - 15, 60, 30), (100 - i * 50).ToString(), 17, muted, true);
            }
            for (int i = 0; i <= divisions; i++)
                Fill(R(area.x + area.width * i * interval / timeline.Duration, area.y, 1, area.height),
                     slate);
            HpLine(area, timeline.B, self, timeline.Duration, aqua, 8);
            HpLine(area, timeline.A, self, timeline.Duration, orange, 4);
            Value(top + 35, "B", timeline.B, aqua, 10);
            Value(top + 87, "A", timeline.A, orange, 6);

            void Value(float y, string label, BattleResult match, Color color, int radius)
            {
                var badge = R(65, y, 43, 39);
                Plate(badge, color, 8);
                Text(badge, label, 21, ink, true, true);
                bool ended = timelineTick >= match.Frames.Count;
                float hp = FrameHp(match.Frames[Mathf.Min(timelineTick, match.Frames.Count - 1)], self);
                Text(R(118, y - 1, 134, 42), hp.ToString("0.#"), 28, ended ? muted : color, false, true);
                if (!ended)
                {
                    float point = area.yMax - area.height * hp / BattleSimulation.MaxHp;
                    Plate(R(cursor - radius, point - radius, radius * 2, radius * 2), color, radius);
                }
            }
        }
    }
}
}
