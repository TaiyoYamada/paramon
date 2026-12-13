using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private readonly List<int> batchChangedIndices = new List<int>();
    private bool batchChangedOnly;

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
        var move = GameCopy.EnemyMoves[batchPreviewEnemy];
        Text(R(446, 140, 407, 55), GameCopy.EnemyName(batchPreviewEnemy), 31, white, true, true);
        EnemyMoveIcon(R(555, 198, 186, 186), batchPreviewEnemy);
        Text(R(446, 384, 407, 54), move.Name, 29, gold, true, true);
        Text(R(446, 438, 407, 57), move.Attack, 21, white, true);
        MoveHint(R(442, 503, 413, 78), move.Hint);

        Panel(R(895, 487, 275, 115));
        Text(R(915, 493, 231, 36), L.T("batch.battle_setup"), 20, white, false, true);
        SeedKey(R(908, 532, 250, 57));

        Panel(R(423, 625, 749, 197));
        Text(R(450, 644, 248, 41), L.T("batch.selected"), 23, white, false, true);
        Text(R(450, 685, 248, 58), L.F("batch.roster_count", count, batchEnemies.Length), 36, gold, false,
             true);
        float gap = 230f / batchEnemies.Length;
        for (int opponent = 0; opponent < batchEnemies.Length; opponent++)
        {
            Plate(R(452 + opponent * gap, 756, gap - 2, 10), batchEnemies[opponent] ? orange : ink, 2);
        }
        string hint = count == 0   ? L.T("batch.tap_a_card_to_pick")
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
        int previousStart =
            notebook.Entries.FindIndex(record => CurrentEnemy(record) && !string.IsNullOrEmpty(record.Batch));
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
        batchChangedIndices.Clear();
        if (comparableBatch)
        {
            for (int index = 0; index < batchRecords.Count; index++)
            {
                if (previousBatch[index].Outcome != batchRecords[index].Outcome)
                    batchChangedIndices.Add(index);
            }
        }
        notebook.Entries.InsertRange(0, batchRecords);
        firstRecord = 0;
        secondRecord = 1;
        historyOffset = 0;
        PersistHistory();
        batchChangedOnly = false;
        batchOffset = 0;
        Go(Page.BatchResult);
    }

    private void BatchResult()
    {
        if (comparableBatch)
        {
            // 一度のまとめて対戦では、全員と同じ設定で戦う。
            var (countChanged, name, from, to) =
                GameCopy.FirstChange(previousBatch[0].Settings, batchRecords[0].Settings);
            Plate(R(518, 19, 319, 87), ink, 14);
            Text(R(529, 23, 297, 33), L.T("batch.same_seeds"), 17, aqua, true, true);
            string label = countChanged switch {
                0 => L.T("match.same_settings"),
                1 => $"{name}  {from} → {to}",
                _ => name + "  " + L.F("match.more", countChanged - 1)
            };
            Text(R(528, 55, 299, 45), label, 20, white, true, true);
        }
        if (Button(R(849, 30, 323, 68), L.T("batch.tune"), white, 23, symbol: ButtonIcon.Settings))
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
            StatIcon(R(56, y + 4, 42, 42), metric);
            Text(R(104, y - 2, 197, 54), GameCopy.Metrics[metric], 21, active ? ink : white, false, active);
            if (Press(row))
                batchMetric = metric;
        }
        if (Button(R(46, 746, 266, 56), L.T("batch.battle_log"), null, 22, symbol: ButtonIcon.Notebook))
            OpenBatchHistory();

        string title = GameCopy.Metrics[batchMetric] + (batchMetric == 0 ? "" : L.T("batch.avg"));
        Text(R(375, 134, comparableBatch ? 380 : 606, 45), title, 29, white, false, true);
        if (comparableBatch &&
            Button(R(759, 131, 245, 50),
                   batchChangedOnly ? L.T("batch.show_all_opponents")
                                    : L.F("batch.changed_outcomes", batchChangedIndices.Count),
                   batchChangedOnly ? gold : null, 20))
        {
            batchChangedOnly = !batchChangedOnly;
            batchOffset = 0;
        }
        Plate(R(1014, 137, 134, 39), ink, 12);
        Text(R(1017, 137, 128, 39), batchRecords.Count + L.T("batch.battles"), 22, gold, true, true);

        float maximum = BatchGraphMaximum();
        float? current = BatchAverage(batchRecords);
        Plate(R(373, 184, 775, batchMetric == 0 && comparableBatch ? 132 : 113), ink, 14);
        if (comparableBatch)
        {
            float? previous = BatchAverage(previousBatch);
            BatchSummary(190, L.T("batch.last_run"), previousBatch, previous, maximum, aqua);
            BatchSummary(230, L.T("batch.this_run"), batchRecords, current, maximum, orange);
            string change =
                current.HasValue && previous.HasValue ? BatchChange(current.Value, previous.Value) : "―";
            Text(R(851, batchMetric == 0 ? 274 : 262, 281, 34), L.T("batch.change") + change, 19, gold, true,
                 true);
        }
        else
        {
            BatchSummary(190, L.T("batch.this_run"), batchRecords, current, maximum, orange);
            string message = previousBatch.Count == 0 ? L.T("batch.compare_next_batch")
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
        const float previousColumn = 701;
        float currentColumn = comparableBatch ? 859 : previousColumn;
        if (comparableBatch)
            Text(R(previousColumn, 332, 146, 30), L.T("batch.last_run"), 19, aqua, true, true);
        Text(R(currentColumn, 332, 146, 30), L.T("batch.this_run"), 19, orange, true, true);

        int count = batchChangedOnly ? batchChangedIndices.Count : batchRecords.Count;
        if (count == 0)
        {
            Text(R(391, 447, 740, 65), L.T("batch.no_outcome_changes"), 24, muted, true);
            return;
        }

        const int rows = 8;
        float rowPitch = Mathf.Min(75, 376f / Mathf.Min(rows, count));
        float rowHeight = rowPitch - 3;
        int pageEnd = Mathf.Min(batchOffset + rows, count);
        for (int slot = batchOffset; slot < pageEnd; slot++)
        {
            int index = batchChangedOnly ? batchChangedIndices[slot] : slot;
            var record = batchRecords[index];
            float top = 365 + (slot - batchOffset) * rowPitch;
            float y = top + (rowHeight - 44) * .5f;
            Plate(R(373, top, 775, rowHeight), ink, 8);
            Portrait(R(379, top + 1, 57, rowHeight - 2), record.Enemy + 1);
            Text(R(438, y, 164, 43), GameCopy.EnemyName(record.Enemy), 19, white, false, true);
            Text(R(606, y, 90, 43), GameCopy.EnemyMoves[record.Enemy].Name, 15, muted);
            BatchResultValue(currentColumn, y, record, maximum, orange);
            if (comparableBatch)
            {
                BatchResultValue(previousColumn, y, previousBatch[index], maximum, aqua);
                if (Button(R(1018, top + 1, 128, rowHeight - 2), L.T("batch.compare"), null, 19))
                {
                    OpenBatchHistory(index);
                    return;
                }
            }
        }
        if (Button(R(375, 751, 111, 50), "", enabled: batchOffset > 0, symbol: ButtonIcon.PreviousPage))
            batchOffset -= rows;
        if (Button(R(1036, 751, 111, 50), "", enabled: batchOffset + rows < count,
                   symbol: ButtonIcon.NextPage))
            batchOffset += rows;
        Text(R(492, 751, 539, 50),
             L.F("batch.battle_range", batchOffset + 1, Mathf.Min(batchOffset + rows, count), count), 20,
             muted, true);
    }

    private void OpenBatchHistory(int index = -1)
    {
        if (comparableBatch)
        {
            if (index == -1)
                index = batchChangedIndices.Count > 0 ? batchChangedIndices[0] : 0;
            int current = notebook.Entries.IndexOf(batchRecords[index]);
            int previous = notebook.Entries.IndexOf(previousBatch[index]);
            if (current >= 0 && previous >= 0)
            {
                firstRecord = current;
                secondRecord = previous;
                historyOffset = firstRecord / 5 * 5;
                historyMetric = Mathf.Max(3, batchMetric);
                historyChangesOnly = true;
            }
        }
        Go(Page.History);
    }

    private void BatchSummary(float y, string label, List<Record> records, float? average, float maximum,
                              Color color)
    {
        Text(R(390, y, 94, 39), label, 20, color, false, true);
        Text(R(491, y, 125, 39), average.HasValue ? GameCopy.MetricValue(batchMetric, average.Value) : "―",
             29, white, false, true);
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
        else if (average.HasValue)
            Gauge(R(625, y + 15, 181, 12), average.Value, maximum, color);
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
        Text(R(x, y, 146, 33), HistoryMetric(record, batchMetric), 19, white, true, true);
        if (record.HasSample(batchMetric))
            Gauge(R(x + 10, y + 33, 126, 7), record.Metrics[batchMetric], maximum, color);
    }

    private float? BatchAverage(List<Record> records)
    {
        float sum = 0;
        int count = 0;
        foreach (var record in records)
        {
            if (!record.HasSample(batchMetric))
                continue;
            sum += record.Metrics[batchMetric];
            count++;
        }
        return count > 0 ? sum / count : null;
    }
}
}
