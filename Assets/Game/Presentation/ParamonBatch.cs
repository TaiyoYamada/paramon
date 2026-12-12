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
        Text(R(48, 137, 335, 45), "［相手{あいて}］を［選{えら}］ぶ", 25, white, false, true);
        int count = 0;
        int styles = GameCopy.Styles.Length;
        for (int model = 0; model < GameCopy.Models.Length; model++)
        {
            int picked = 0;
            for (int style = 0; style < styles; style++)
            {
                if (batchEnemies[model * styles + style])
                    picked++;
            }
            count += picked;
            float x = 46 + (model % 2) * 175;
            float y = 190 + (model / 2) * 104;
            bool active = batchModel == model;
            Rect card = R(x, y, 163, 96);
            Tile(card, active);
            Portrait(R(x + 5, y + 4, 80, 58), model + 1);
            Text(R(x + 86, y + 13, 69, 38), $"{picked}/{styles}", 20, active ? ink : gold, true, true);
            Text(R(x + 5, y + 57, 153, 37), GameCopy.Models[model], 19, active ? ink : white, true, true);
            if (Press(card))
                batchModel = model;
        }

        if (Button(R(46, 748, 160, 52), "すべて［選{えら}］ぶ", null, 20, count < batchEnemies.Length))
            System.Array.Fill(batchEnemies, true);
        if (Button(R(222, 748, 165, 52), "［選{えら}］び［直{なお}］す", null, 20, count > 0))
            System.Array.Clear(batchEnemies, 0, batchEnemies.Length);

        ArenaPicker();
        Panel(R(423, 124, 451, 478));
        Text(R(446, 136, 407, 55), GameCopy.Models[batchModel], 31, white, false, true);
        for (int style = 0; style < styles; style++)
        {
            int opponent = batchModel * styles + style;
            bool chosen = batchEnemies[opponent];
            float y = 199 + style * 77;
            Rect card = R(443, y, 411, 68);
            Plate(card, chosen ? new Color32(72, 55, 40, 255) : ink, 13);
            Plate(R(455, y + 17, 32, 32), chosen ? orange : new Color32(67, 73, 78, 255), 8);
            if (chosen)
            {
                Beam(new Vector2(461, y + 32), new Vector2(469, y + 41), 5, ink);
                Beam(new Vector2(466, y + 41), new Vector2(482, y + 25), 5, ink);
            }
            Text(R(501, y + 1, 336, 33), GameCopy.Styles[style], 22, chosen ? orange : white, false, true);
            Text(R(501, y + 34, 336, 32), GameCopy.Traits[style], 18, muted);
            if (Press(card))
                batchEnemies[opponent] = !chosen;
        }

        Panel(R(423, 625, 749, 197));
        Plate(R(444, 647, 253, 54), ink, 14);
        Text(R(451, 646, 239, 56), "［選{えら}］んだ［相手{あいて}］  " + count + "［体{たい}］", 24, gold,
             true, true);
        Text(R(713, 648, 434, 52),
             randomSeed ? "バトルのはじまりを［毎回{まいかい}］［変{か}］える。"
                        : "［同{おな}］じ［相手{あいて}］と、［同{おな}］じはじまりで［比{くら}］べられる。",
             20, muted);
        if (Button(R(444, 727, 283, 63), randomSeed ? "ばらばら" : "［同{おな}］じはじまり", null, 23))
            randomSeed = !randomSeed;
        if (Button(R(749, 727, 402, 63), "まとめて［対戦{たいせん}］する", orange, 26, count > 0))
            RunBatch();
    }

    private void RunBatch()
    {
        PersistPlayer();
        networkBattle = false;
        localSecond = false;
        int previousStart = notebook.Entries.FindIndex(record => !string.IsNullOrEmpty(record.Batch));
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
        if (Button(R(849, 30, 323, 68), "パラメータ［調整{ちょうせい}］", white, 23,
                   symbol: HomeIcon.Settings))
            Go(Page.Settings);
        Panel(R(28, 124, 302, 698));
        Panel(R(350, 124, 822, 698));
        Text(R(48, 139, 262, 46), "［見{み}］たい［成績{せいせき}］", 25, white, false, true);
        for (int metric = 0; metric < GameCopy.Metrics.Length; metric++)
        {
            float y = 191 + metric * 65;
            Rect row = R(46, y, 266, 54);
            bool active = batchMetric == metric;
            Tile(row, active);
            Text(R(59, y, 240, 54), GameCopy.Metrics[metric], 21, active ? ink : white, false, active);
            if (Press(row))
                batchMetric = metric;
        }
        if (Button(R(46, 746, 266, 56), "［対戦成績{たいせんせいせき}］", null, 22))
            Go(Page.History);

        string title = GameCopy.Metrics[batchMetric] + (batchMetric == 0 ? "" : "の［平均{へいきん}］");
        Text(R(375, 134, 604, 45), title, 29, white, false, true);
        Plate(R(1014, 137, 134, 39), ink, 12);
        Text(R(1017, 137, 128, 39), batchRecords.Count + "［戦{せん}］", 22, gold, true, true);

        float current = BatchAverage(batchRecords);
        Plate(R(373, 183, 243, 97), ink, 14);
        Text(R(387, 187, 215, 35), "［今回{こんかい}］", 20, orange, false, true);
        Text(R(387, 223, 215, 49), GameCopy.MetricValue(batchMetric, current), 34, orange, false, true);
        if (comparableBatch)
        {
            float previous = BatchAverage(previousBatch);
            Plate(R(638, 183, 243, 97), ink, 14);
            Text(R(652, 187, 215, 35), "［前回{ぜんかい}］", 20, aqua, false, true);
            Text(R(652, 223, 215, 49), GameCopy.MetricValue(batchMetric, previous), 34, aqua, false, true);

            Plate(R(903, 183, 245, 97), ink, 14);
            Text(R(917, 187, 217, 35), "［前回{ぜんかい}］からの［差{さ}］", 20, gold, false, true);
            float delta = current - previous;
            string deltaValue = batchMetric == 0 || batchMetric == 4 || batchMetric == 5
                                    ? (delta * 100).ToString("+0;-0;0") + " ポイント"
                                    : (delta > 0 ? "+" : "") + GameCopy.MetricValue(batchMetric, delta);
            Text(R(917, 223, 217, 49), deltaValue, 34, gold, false, true);
        }
        else
        {
            string message =
                previousBatch.Count > 0
                    ? "［前回{ぜんかい}］とは［相手{あいて}］とはじまりがそろっていないよ。"
                    : "［相手{あいて}］とはじまりをそろえると、［次{つぎ}］に［比{くら}］べられるよ。";
            Text(R(644, 184, 498, 94), message, 22, muted);
        }

        if (batchMetric == 5)
            Text(R(376, 286, 767, 37), GameCopy.DodgeRateHelp, 18, muted);
        Text(R(389, 326, 366, 32), "［相手{あいて}］", 19, muted);
        Text(R(693, 326, 157, 32), "［今回{こんかい}］", 19, orange, true, true);
        if (comparableBatch)
            Text(R(855, 326, 157, 32), "［前回{ぜんかい}］", 19, aqua, true, true);
        for (int index = batchOffset; index < Mathf.Min(batchOffset + 8, batchRecords.Count); index++)
        {
            var record = batchRecords[index];
            float y = 361 + (index - batchOffset) * 45;
            if ((index - batchOffset) % 2 == 0)
                Plate(R(373, y, 775, 43), ink, 8);
            Portrait(R(386, y, 42, 42), record.Enemy / GameCopy.Styles.Length + 1);
            Text(R(441, y, 248, 43), record.Opponent, 20);
            Text(R(693, y, 157, 43), BatchValue(record), 22,
                 batchMetric == 0 ? OutcomeColor(record.Outcome) : orange, true, true);
            if (comparableBatch)
            {
                Text(R(855, y, 157, 43), BatchValue(previousBatch[index]), 22,
                     batchMetric == 0 ? OutcomeColor(previousBatch[index].Outcome) : aqua, true, true);
                if (Button(R(1018, y, 128, 43), "［比{くら}］べる", null, 19))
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
        if (Button(R(375, 750, 101, 50), "〈", null, 23, batchOffset > 0))
            batchOffset -= 8;
        if (Button(R(1046, 750, 101, 50), "〉", null, 23, batchOffset + 8 < batchRecords.Count))
            batchOffset += 8;
        Text(R(489, 750, 542, 50), $"{batchOffset / 8 + 1} / {(batchRecords.Count + 7) / 8}", 20, muted,
             true);
    }

    private float BatchAverage(List<Record> records)
    {
        float sum = 0;
        foreach (var record in records)
            sum += record.Metrics[batchMetric];
        return sum / records.Count;
    }

    private string BatchValue(Record record) => batchMetric == 0
                                                    ? Outcome(record.Outcome)
                                                    : GameCopy.MetricValue(batchMetric,
                                                                           record.Metrics[batchMetric]);
}
}
