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
        int count = 0;
        foreach (bool chosen in batchEnemies)
        {
            if (chosen)
                count++;
        }

        int styles = GameCopy.Styles.Length;
        Text(R(48, 136, 335, 42), "どの［相手{あいて}］とバトル？", 25, white, false, true);
        for (int model = 0; model < GameCopy.Models.Length; model++)
        {
            float x = 46 + model % 2 * 175;
            float y = 183 + model / 2 * 111;
            bool active = batchModel == model;
            Rect card = R(x, y, 163, 103);
            Tile(card, active);
            Portrait(R(x + 10, y + 5, 69, 60), model + 1);
            int picked = 0;
            for (int style = 0; style < styles; style++)
            {
                bool chosen = batchEnemies[model * styles + style];
                if (chosen)
                    picked++;
                Plate(R(x + 84 + style * 13, y + 47, 10, 7),
                      chosen ? (active ? ink : orange) : (active ? slate : muted * .42f), 2);
            }
            Text(R(x + 82, y + 10, 66, 36), $"{picked}/{styles}", 24, active ? ink : white, true, true);
            Text(R(x + 5, y + 63, 153, 36), GameCopy.Models[model], 20, active ? ink : white, true, true);
            if (Press(card))
                batchModel = model;
        }

        if (Button(R(46, 748, 160, 52), "すべて［選{えら}］ぶ", null, 20, count < batchEnemies.Length))
            System.Array.Fill(batchEnemies, true);
        if (Button(R(222, 748, 165, 52), "［選{えら}］び［直{なお}］す", null, 20, count > 0))
            System.Array.Clear(batchEnemies, 0, batchEnemies.Length);

        ArenaPicker();
        Panel(R(423, 124, 451, 478));
        Portrait(R(444, 137, 54, 53), batchModel + 1);
        Text(R(508, 136, 345, 55), GameCopy.Models[batchModel], 30, white, false, true);
        for (int style = 0; style < styles; style++)
        {
            int opponent = batchModel * styles + style;
            bool chosen = batchEnemies[opponent];
            float y = 199 + style * 77;
            Rect card = R(443, y, 411, 68);
            Tile(card, chosen);
            Plate(R(457, y + 17, 34, 34), chosen ? ink : slate, 8);
            if (chosen)
            {
                Beam(new Vector2(463, y + 32), new Vector2(471, y + 40), 5, white);
                Beam(new Vector2(468, y + 40), new Vector2(484, y + 24), 5, white);
            }
            Portrait(R(499, y + 5, 56, 57), batchModel + 1, style);
            Text(R(565, y + 1, 277, 35), GameCopy.Styles[style], 23, chosen ? ink : white, false, true);
            Text(R(565, y + 33, 277, 33), GameCopy.Traits[style], 19, chosen ? ink : muted);
            if (Press(card))
                batchEnemies[opponent] = !chosen;
        }

        Panel(R(895, 487, 275, 115));
        Text(R(915, 497, 231, 36), "バトルのはじまり", 20, white, false, true);
        if (Button(R(914, 537, 236, 46), randomSeed ? "ばらばら  〉" : "［同{おな}］じはじまり  〉", null,
                   20))
            randomSeed = !randomSeed;

        Panel(R(423, 625, 749, 197));
        Text(R(450, 644, 248, 41), "［選{えら}］んだ［相手{あいて}］", 23, white, false, true);
        Text(R(450, 685, 248, 58), $"{count} / {batchEnemies.Length}［体{{たい}}］", 36, gold, false, true);
        Plate(R(452, 756, 230, 10), ink, 5);
        for (int opponent = 0; opponent < batchEnemies.Length; opponent++)
        {
            if (batchEnemies[opponent])
                Plate(R(452 + opponent * 4.6f, 756, 3.6f, 10), orange, 1);
        }
        Text(
            R(710, 646, 435, 55),
            count == 0 ? "［相手{あいて}］を1［体{たい}］［以上{いじょう}］［選{えら}］ぼう。"
            : randomSeed
                ? "はじまりが［毎回{まいかい}］［変{か}］わるよ。"
                : "［前回{ぜんかい}］も「［同{おな}］じはじまり」で、［相手{あいて}］が［同{おな}］じなら［比{くら}］べられるよ。",
            20, muted);
        if (Button(R(710, 716, 441, 75), "まとめて［対戦{たいせん}］する", orange, 27, count > 0))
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
        Text(R(375, 134, 606, 45), title, 29, white, false, true);
        Plate(R(1014, 137, 134, 39), ink, 12);
        Text(R(1017, 137, 128, 39), batchRecords.Count + "［戦{せん}］", 22, gold, true, true);

        float maximum = BatchGraphMaximum();
        float current = BatchAverage(batchRecords);
        Plate(R(373, 184, 775, 113), ink, 14);
        BatchSummary(190, "［今回{こんかい}］", batchRecords, current, maximum, orange);
        if (comparableBatch)
        {
            float previous = BatchAverage(previousBatch);
            BatchSummary(230, "［前回{ぜんかい}］", previousBatch, previous, maximum, aqua);
            string change = BatchChange(current, previous);
            Text(R(851, 262, 281, 34), "［前回{ぜんかい}］との［差{さ}］  " + change, 19, gold, true, true);
        }
        else
        {
            string message =
                previousBatch.Count == 0
                    ? "［同{おな}］じ［相手{あいて}］・はじまりで［試{ため}］すと、［次{つぎ}］に［比{くら}］べられるよ。"
                    : "［前回{ぜんかい}］と［相手{あいて}］かはじまりが［違{ちが}］うので、［今回{こんかい}］の［成績{せいせき}］を［見{み}］よう。";
            Text(R(390, 231, 742, 36), message, 20, muted);
        }
        if (batchMetric != 0)
        {
            Text(R(625, 260, 58, 33), GameCopy.MetricValue(batchMetric, 0), 16, muted);
            Text(R(754, 260, 104, 33), GameCopy.MetricValue(batchMetric, maximum), 16, muted, true);
        }

        if (batchMetric == 5)
            Text(R(376, 298, 767, 34), GameCopy.DodgeRateHelp, 18, muted);
        Text(R(389, 332, 285, 30), "［相手{あいて}］", 19, muted);
        Text(R(701, 332, 146, 30), "［今回{こんかい}］", 19, orange, true, true);
        if (comparableBatch)
            Text(R(859, 332, 146, 30), "［前回{ぜんかい}］", 19, aqua, true, true);

        const int rows = 8;
        float rowPitch = Mathf.Min(75, 376f / Mathf.Min(rows, batchRecords.Count));
        float rowHeight = rowPitch - 3;
        for (int index = batchOffset; index < Mathf.Min(batchOffset + rows, batchRecords.Count); index++)
        {
            var record = batchRecords[index];
            float top = 365 + (index - batchOffset) * rowPitch;
            float y = top + (rowHeight - 44) * .5f;
            Plate(R(373, top, 775, rowHeight), ink, 8);
            int model = record.Enemy / GameCopy.Styles.Length;
            int style = record.Enemy % GameCopy.Styles.Length;
            Portrait(R(379, top + 1, 57, rowHeight - 2), model + 1, style);
            Text(R(438, y, 145, 43), GameCopy.Models[model], 19, white, false, true);
            Text(R(589, y, 107, 43), GameCopy.Styles[style], 18, muted);
            BatchResultValue(701, y, record, maximum, orange);
            if (comparableBatch)
            {
                BatchResultValue(859, y, previousBatch[index], maximum, aqua);
                if (Button(R(1018, top + 1, 128, rowHeight - 2), "［比{くら}］べる", null, 19))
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
            $"{batchOffset + 1}〜{Mathf.Min(batchOffset + rows, batchRecords.Count)} / {batchRecords.Count}［戦{{せん}}］",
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
            Text(R(822, y, 78, 39), $"{wins}［勝{{しょう}}］", 20, orange, false, true);
            Text(R(904, y, 78, 39), $"{losses}［敗{{はい}}］", 20, coral, false, true);
            Text(R(986, y, 145, 39), $"{draws}［引{{ひ}}］き［分{{わ}}］け", 20, gold, false, true);
        }
        else
        {
            BatchBar(R(625, y + 15, 181, 12), average, maximum, color);
        }
    }

    private string BatchChange(float current, float previous)
    {
        bool rate = batchMetric == 0 || batchMetric == 4 || batchMetric == 5;
        float delta = current - previous;
        string absolute = rate ? (Mathf.Abs(delta) * 100).ToString("0.#") + "ポイント"
                               : GameCopy.MetricValue(batchMetric, Mathf.Abs(delta));
        if (Mathf.Approximately(current, previous))
            return "［変化{へんか}］なし";
        if (absolute == (rate ? "0ポイント" : GameCopy.MetricValue(batchMetric, 0)))
            return delta > 0 ? "わずかに↑" : "わずかに↓";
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
        BatchBar(R(x + 10, y + 33, 126, 7), value, maximum, color);
    }

    private void BatchBar(Rect area, float value, float maximum, Color color)
    {
        Plate(area, slate, area.height / 2);
        if (value > 0)
            Plate(R(area.x, area.y, area.width * Mathf.Clamp01(value / maximum), area.height), color,
                  area.height / 2);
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
