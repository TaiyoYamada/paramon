using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private void Batch()
    {
        Panel(R(28, 124, 376, 698));
        Text(R(48, 136, 335, 42), L.T("batch.who_s_in_the_batch"), 25, white, false, true);
        int first = batchRosterPage * EnemiesPerPage;
        for (int slot = 0; slot < EnemiesPerPage; slot++)
        {
            int opponent = first + slot;
            Rect card = R(46 + slot % 2 * 175, 183 + slot / 2 * 101, 163, 95);
            if (EnemyCard(card, opponent, batchEnemies[opponent]))
            {
                batchPreviewEnemy = opponent;
                batchEnemies[opponent] = !batchEnemies[opponent];
            }
        }
        RosterPages(R(46, 690, 340, 43), ref batchRosterPage);

        int count = 0;
        foreach (bool chosen in batchEnemies)
        {
            if (chosen)
                count++;
        }
        if (Button(R(46, 750, 160, 53), L.T("batch.select_all"), null, 20, count < batchEnemies.Length))
        {
            System.Array.Fill(batchEnemies, true);
            count = batchEnemies.Length;
        }
        if (Button(R(222, 750, 165, 53), L.T("batch.clear_all"), null, 20, count > 0))
        {
            System.Array.Clear(batchEnemies, 0, batchEnemies.Length);
            count = 0;
        }

        ArenaPicker();
        Panel(R(423, 124, 451, 478));
        Plate(R(443, 143, 411, 188), ink, 12, graphite);
        Portrait(R(541, 145, 214, 184), batchPreviewEnemy + 1);
        Text(R(446, 335, 407, 53), GameCopy.EnemyName(batchPreviewEnemy), 30, white, false, true);
        var move = GameCopy.EnemyMoves[batchPreviewEnemy];
        MoveIcon(R(443, 389, 41, 41), 9);
        Text(R(491, 384, 360, 51), move.Name, 25, gold, false, true);
        Text(R(446, 440, 407, 56), move.Attack, 21);
        Text(R(446, 502, 407, 33), L.T("batch.dodge_tip"), 18, aqua, false, true);
        Text(R(446, 535, 407, 49), move.Hint, 21, white, false, true);

        Panel(R(895, 487, 275, 115));
        Text(R(915, 493, 231, 36), L.T("batch.battle_setup"), 20, white, false, true);
        SeedKey(R(908, 532, 250, 57));

        Panel(R(423, 625, 749, 197));
        Text(R(450, 644, 248, 41), L.T("batch.selected"), 23, white, false, true);
        Text(R(450, 685, 248, 58), L.F("batch.roster_count", count, batchEnemies.Length), 36, gold, false, true);
        float gap = 230f / batchEnemies.Length;
        for (int opponent = 0; opponent < batchEnemies.Length; opponent++)
        {
            Plate(R(452 + opponent * gap, 756, gap - 2, 10), batchEnemies[opponent] ? orange : ink, 2);
        }
        string hint = count == 0 ? L.T("batch.tap_a_card_to_pick")
                              : randomSeed ? L.T("batch.a_fresh_seed_for_each")
                                           : L.T("batch.use_the_same_opponents_and");
        Text(R(710, 646, 435, 55), hint, 20, muted);
        if (Button(R(710, 716, 441, 75), L.T("batch.start_batch"), orange, 27, count > 0))
            RunBatch();
    }

    private void RunBatch()
    {
        PersistPlayer();
        networkBattle = false;
        localSecond = false;
        int previousStart = notebook.Entries.FindIndex(record => CurrentEnemy(record) && !string.IsNullOrEmpty(record.Batch));
        previousBatch = new List<Record>();
        if (previousStart >= 0)
        {
            string previousId = notebook.Entries[previousStart].Batch;
            for (int index = previousStart;
                 index < notebook.Entries.Count && notebook.Entries[index].Batch == previousId; index++)
                previousBatch.Add(notebook.Entries[index]);
        }

        batchRecords.Clear();
        string batchId = System.Guid.NewGuid().ToString("N");
        for (int opponent = 0; opponent < batchEnemies.Length; opponent++)
        {
            if (!batchEnemies[opponent])
                continue;
            int seed = SoloSeed(opponent);
            var battle = BattleSimulation.Run(player.Settings, opponent, seed);
            var record = MakeRecord(battle, GameCopy.EnemyName(opponent), opponent, seed);
            record.Batch = batchId;
            batchRecords.Add(record);
        }
        comparableBatch = previousBatch.Count == batchRecords.Count;
        for (int index = 0; comparableBatch && index < batchRecords.Count; index++)
        {
            comparableBatch = previousBatch[index].Enemy == batchRecords[index].Enemy &&
                              previousBatch[index].Seed == batchRecords[index].Seed;
        }
        notebook.Entries.InsertRange(0, batchRecords);
        firstRecord = 0;
        secondRecord = 1;
        historyOffset = 0;
        PersistHistory();
        batchOffset = 0;
        Go(Page.BatchResult);
    }

    private void BatchResult()
    {
        if (Button(R(849, 30, 323, 68), L.T("batch.tune"), white, 23,
                   symbol: HomeIcon.Settings))
            Go(Page.Settings);
        Panel(R(28, 124, 302, 698));
        Panel(R(350, 124, 822, 698));
        Text(R(48, 139, 262, 46), L.T("batch.pick_a_stat"), 25, white, false, true);
        for (int metric = 0; metric < GameCopy.Metrics.Length; metric++)
        {
            float y = 191 + metric * 65;
            Rect row = R(46, y, 266, 54);
            bool active = batchMetric == metric;
            y += Tile(row, active);
            Text(R(59, y, 240, 54), GameCopy.Metrics[metric], 21, active ? ink : white, false, active);
            if (Press(row))
                batchMetric = metric;
        }
        if (Button(R(46, 746, 266, 56), L.T("batch.battle_log"), null, 22))
            Go(Page.History);

        string title = GameCopy.Metrics[batchMetric] + (batchMetric == 0 ? "" : L.T("batch.avg"));
        Text(R(375, 134, 606, 45), title, 29, white, false, true);
        Plate(R(1014, 137, 134, 39), ink, 12);
        Text(R(1017, 137, 128, 39), batchRecords.Count + L.T("batch.battles"), 22, gold, true, true);

        float maximum = BatchGraphMaximum();
        float current = BatchAverage(batchRecords);
        Plate(R(373, 184, 775, batchMetric == 0 && comparableBatch ? 132 : 113), ink, 14);
        BatchSummary(190, L.T("batch.this_run"), batchRecords, current, maximum, orange);
        if (comparableBatch)
        {
            float previous = BatchAverage(previousBatch);
            BatchSummary(230, L.T("batch.last_run"), previousBatch, previous, maximum, aqua);
            string change = BatchChange(current, previous);
            Text(R(851, batchMetric == 0 ? 274 : 262, 281, 34), L.T("batch.change") + change,
                 19, gold, true, true);
        }
        else
        {
            string message =
                previousBatch.Count == 0
                    ? L.T("batch.compare_next_batch")
                    : L.T("batch.the_opponents_or_seeds_changed");
            Text(R(390, 231, 742, 36), message, 20, muted);
        }
        if (batchMetric != 0)
        {
            Text(R(625, 260, 58, 33), GameCopy.MetricValue(batchMetric, 0), 16, muted);
            Text(R(754, 260, 104, 33), GameCopy.MetricValue(batchMetric, maximum), 16, muted, true);
        }

        if (batchMetric == 5)
            Text(R(376, 298, 767, 34), GameCopy.DodgeRateHelp, 18, muted);
        Text(R(389, 332, 285, 30), L.T("batch.opponent"), 19, muted);
        Text(R(701, 332, 146, 30), L.T("batch.this_run"), 19, orange, true, true);
        if (comparableBatch)
            Text(R(859, 332, 146, 30), L.T("batch.last_run"), 19, aqua, true, true);

        const int rows = 8;
        float rowPitch = Mathf.Min(75, 376f / Mathf.Min(rows, batchRecords.Count));
        float rowHeight = rowPitch - 3;
        for (int index = batchOffset; index < Mathf.Min(batchOffset + rows, batchRecords.Count); index++)
        {
            var record = batchRecords[index];
            float top = 365 + (index - batchOffset) * rowPitch;
            float y = top + (rowHeight - 44) * .5f;
            Plate(R(373, top, 775, rowHeight), ink, 8);
            Portrait(R(379, top + 1, 57, rowHeight - 2), record.Enemy + 1);
            Text(R(438, y, 164, 43), GameCopy.EnemyName(record.Enemy), 19, white, false, true);
            Text(R(606, y, 90, 43), GameCopy.EnemyMoves[record.Enemy].Name, 15, muted);
            BatchResultValue(701, y, record, maximum, orange);
            if (comparableBatch)
            {
                BatchResultValue(859, y, previousBatch[index], maximum, aqua);
                if (Button(R(1018, top + 1, 128, rowHeight - 2), L.T("batch.compare"), null, 19))
                {
                    firstRecord = notebook.Entries.IndexOf(record);
                    secondRecord = notebook.Entries.IndexOf(previousBatch[index]);
                    historyOffset = firstRecord / 5 * 5;
                    historyMetric = Mathf.Max(3, batchMetric);
                    historyChangesOnly = true;
                    Go(Page.History);
                    return;
                }
            }
        }
        if (Button(R(375, 751, 111, 50), "〈", null, 23, batchOffset > 0))
            batchOffset -= rows;
        if (Button(R(1036, 751, 111, 50), "〉", null, 23, batchOffset + rows < batchRecords.Count))
            batchOffset += rows;
        Text(
            R(492, 751, 539, 50),
            L.F("batch.battle_range", batchOffset + 1, Mathf.Min(batchOffset + rows, batchRecords.Count), batchRecords.Count),
            20, muted, true);
    }

    private void BatchSummary(float y, string label, List<Record> records, float average, float maximum,
                              Color color)
    {
        Text(R(390, y, 94, 39), label, 20, color, false, true);
        Text(R(491, y, 125, 39), GameCopy.MetricValue(batchMetric, average), 29, white, false, true);
        if (batchMetric == 0)
        {
            int wins = 0;
            int draws = 0;
            foreach (var record in records)
            {
                if (record.Outcome == 1)
                    wins++;
                else if (record.Outcome == 0)
                    draws++;
            }

            int losses = records.Count - wins - draws;
            const float x = 625;
            const float width = 181;
            float winWidth = width * wins / records.Count;
            float lossWidth = width * losses / records.Count;
            Plate(R(x, y + 15, winWidth, 12), orange, 2);
            Plate(R(x + winWidth, y + 15, lossWidth, 12), coral, 2);
            Plate(R(x + winWidth + lossWidth, y + 15, width * draws / records.Count, 12), gold, 2);
            Text(R(822, y, 78, 39), L.F("batch.w", wins), 20, orange, false, true);
            Text(R(904, y, 78, 39), L.F("batch.l", losses), 20, coral, false, true);
            Text(R(986, y, 145, 39), L.F("batch.d", draws), 20, gold, false, true);
        }
        else
        {
            Gauge(R(625, y + 15, 181, 12), average, maximum, color);
        }
    }

    private string BatchChange(float current, float previous)
    {
        bool rate = batchMetric == 0 || batchMetric == 4 || batchMetric == 5;
        float delta = current - previous;
        string absolute = rate ? (Mathf.Abs(delta) * 100).ToString("0.#") + L.T("batch.points")
                               : GameCopy.MetricValue(batchMetric, Mathf.Abs(delta));
        if (Mathf.Approximately(current, previous))
            return L.T("batch.no_change");
        if (absolute == (rate ? L.T("batch.no_points") : GameCopy.MetricValue(batchMetric, 0)))
            return delta > 0 ? L.T("batch.slightly_up") : L.T("batch.slightly_down");
        return (delta > 0 ? "↑  +" : "↓  −") + absolute;
    }

    private float BatchGraphMaximum()
    {
        if (batchMetric == 0 || batchMetric == 4 || batchMetric == 5)
            return 1;
        if (batchMetric == 1)
            return BattleSimulation.MaxHp;

        // ページをめくっても、すべての相手で同じ目盛りを使う。
        float largest = 0;
        foreach (var record in batchRecords)
            largest = Mathf.Max(largest, record.Metrics[batchMetric]);
        if (comparableBatch)
        {
            foreach (var record in previousBatch)
                largest = Mathf.Max(largest, record.Metrics[batchMetric]);
        }
        return Mathf.Max(1, Mathf.Ceil(largest));
    }

    private void BatchResultValue(float x, float y, Record record, float maximum, Color color)
    {
        if (batchMetric == 0)
        {
            Text(R(x, y, 146, 43), Outcome(record.Outcome), 20, OutcomeColor(record.Outcome), true, true);
            return;
        }
        float value = record.Metrics[batchMetric];
        Text(R(x, y, 146, 33), GameCopy.MetricValue(batchMetric, value), 19, white, true, true);
        Gauge(R(x + 10, y + 33, 126, 7), value, maximum, color);
    }

    private float BatchAverage(List<Record> records)
    {
        float sum = 0;
        foreach (var record in records)
            sum += record.Metrics[batchMetric];
        return sum / records.Count;
    }
}
}
