using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private void Batch()
    {
        Panel(R(30, 123, 295, 691));
        Text(R(48, 138, 255, 44), "［相手{あいて}］", 25, white, false, true);
        int count = 0;
        for (int model = 0; model < GameCopy.Models.Length; model++)
        {
            int picked = 0;
            for (int style = 0; style < GameCopy.Styles.Length; style++)
            {
                if (batchEnemies[model * 5 + style])
                    picked++;
            }
            count += picked;
            if (Button(R(48, 193 + model * 59, 257, 50), GameCopy.Models[model] + "   " + picked + "/5",
                       batchModel == model ? orange : null, 22))
                batchModel = model;
        }

        ArenaPicker();
        Panel(R(347, 126, 532, 486));
        Text(R(369, 139, 489, 53), GameCopy.Models[batchModel], 29, white, false, true);
        for (int style = 0; style < GameCopy.Styles.Length; style++)
        {
            int opponent = batchModel * 5 + style;
            bool chosen = batchEnemies[opponent];
            if (Button(R(369, 207 + style * 76, 489, 64),
                       (chosen ? "●  " : "○  ") + GameCopy.Styles[style] + "   " + GameCopy.Traits[style],
                       chosen ? orange : null, 18))
                batchEnemies[opponent] = !chosen;
        }

        if (Button(R(912, 407, 240, 53), "50［体{たい}］を［選{えら}］ぶ", null, 20, count < 50))
            System.Array.Fill(batchEnemies, true);
        if (Button(R(912, 474, 240, 53), "［選{えら}］び［直{なお}］す", null, 20, count > 0))
            System.Array.Clear(batchEnemies, 0, batchEnemies.Length);
        Panel(R(347, 639, 823, 175));
        Text(R(368, 657, 746, 45), "［選{えら}］んだ［相手{あいて}］  " + count + "［体{たい}］", 26, white,
             false, true);
        if (Button(R(368, 723, 301, 65), randomSeed ? "ばらばら" : "［同{おな}］じはじまり", null, 24))
            randomSeed = !randomSeed;
        if (Button(R(691, 723, 451, 65), "まとめて［対戦{たいせん}］する", orange, 27, count > 0))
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
        Panel(R(30, 123, 315, 692));
        Panel(R(365, 123, 805, 692));
        Text(R(50, 135, 272, 49), "［見{み}］たい［数{かず}］", 26, white, false, true);
        for (int metric = 0; metric < GameCopy.Metrics.Length; metric++)
        {
            if (Button(R(50, 192 + metric * 65, 274, 54), GameCopy.Metrics[metric],
                       batchMetric == metric ? orange : null, 20))
                batchMetric = metric;
        }
        if (Button(R(50, 735, 274, 56), "［対戦成績{たいせんせいせき}］", null, 22))
            Go(Page.History);

        Text(R(388, 138, 752, 47),
             GameCopy.Metrics[batchMetric] + (batchMetric == 0 ? "" : "の［平均{へいきん}］") + "  /  " +
                 batchRecords.Count + "［戦{せん}］",
             28, orange, false, true);

        Text(R(702, 186, 206, 51), "［今回{こんかい}］  " + BatchAverage(batchRecords), 24, orange, true, true);
        if (comparableBatch)
            Text(R(928, 186, 218, 51), "［前回{ぜんかい}］  " + BatchAverage(previousBatch), 24, white, true,
                 true);
        else if (previousBatch.Count > 0)
            Text(R(388, 186, 305, 51), "［前回{ぜんかい}］とは［相手{あいて}］かはじまりが［違{ちが}］うよ。",
                 16, muted);

        else
            Text(R(388, 186, 305, 51),
                 "［相手{あいて}］とはじまりをそろえて、もう［一度{いちど}］［試{ため}］そう。", 16, muted);

        if (batchMetric == 5)
            Text(R(388, 238, 754, 38), GameCopy.DodgeRateHelp, 18, muted);
        for (int index = batchOffset; index < Mathf.Min(batchOffset + 8, batchRecords.Count); index++)
        {
            var record = batchRecords[index];
            float y = 283 + (index - batchOffset) * 56;
            Fill(R(389, y, 755, 48), ink);
            Text(R(403, y + 1, 294, 46), record.Opponent, 19);
            Text(R(702, y + 1, 206, 46), BatchValue(record), 22, orange, true, true);
            if (comparableBatch)
                Text(R(928, y + 1, 218, 46), BatchValue(previousBatch[index]), 22, white, true, true);
        }
        if (Button(R(389, 746, 354, 50), "〈", null, 24, batchOffset > 0))
            batchOffset -= 8;
        if (Button(R(789, 746, 354, 50), "〉", null, 24, batchOffset + 8 < batchRecords.Count))
            batchOffset += 8;
    }

    private string BatchAverage(List<Record> records)
    {
        float sum = 0;
        foreach (var record in records)
            sum += record.Metrics[batchMetric];
        return GameCopy.MetricValue(batchMetric, sum / records.Count);
    }

    private string BatchValue(Record record) => batchMetric == 0
                                                    ? Outcome(record.Outcome)
                                                    : GameCopy.MetricValue(batchMetric,
                                                                           record.Metrics[batchMetric]);
}
}
