using UnityEngine;

namespace Paramon.Presentation
{
    public sealed partial class ParamonGame
    {
        private void History()
        {
            Panel(R(33, 126, 417, 697));
            Panel(R(470, 126, 697, 697));
            var records = notebook.Entries;
            if (records.Count == 0)
            {
                Text(R(54, 165, 375, 137), "まだ［保存{ほぞん}］したバトルがないよ。", 29, mint, true);
                Text(R(507, 252, 623, 210),
                    "バトルの［結果{けっか}］を［保存{ほぞん}］して、\n［設定{せってい}］や［残{のこ}］りHPを［比{くら}］べよう。", 33, white, true, true);
                return;
            }

            Text(R(55, 143, 371, 53), "［保存{ほぞん}］したバトル " + records.Count + "［件{けん}］", 25, mint, false, true);
            for (int i = historyOffset; i < Mathf.Min(records.Count, historyOffset + 5); i++)
            {
                var record = records[i];
                float y = 208 + (i - historyOffset) * 108;
                Fill(R(54, y, 375, 95), ink);
                Text(R(68, y + 3, 164, 34), record.Date, 18, muted);
                Text(R(68, y + 36, 206, 51), Outcome(record.Outcome) + " ・ " + record.Opponent,
                    19, OutcomeColor(record.Outcome), false, true);
                if (Button(R(281, y + 19, 61, 55), "A", i == firstRecord ? mint : null, 24))
                {
                    if (secondRecord == i)
                        secondRecord = firstRecord;
                    firstRecord = i;
                }
                if (Button(R(353, y + 19, 61, 55), "B", i == secondRecord ? pink : null, 24, records.Count > 1))
                {
                    if (firstRecord == i)
                        firstRecord = secondRecord;
                    secondRecord = i;
                }
            }
            if (Button(R(54, 758, 175, 47), "〈", null, 20, historyOffset > 0))
                historyOffset -= 5;
            if (Button(R(253, 758, 175, 47), "〉", null, 20, historyOffset + 5 < records.Count))
                historyOffset += 5;

            var first = records[firstRecord];
            var second = records.Count > 1 ? records[secondRecord] : null;
            Text(R(497, 143, 633, 55), second != null ? "バトルの［比較{ひかく}］" : "バトルの［記録{きろく}］", 32, white, false, true);
            Text(R(510, 203, 278, 81), "A　" + first.Opponent + "\n" + Outcome(first.Outcome), 25, mint, false, true);
            if (second != null)
                Text(R(809, 203, 300, 81), "B　" + second.Opponent + "\n" + Outcome(second.Outcome), 25, pink, false, true);
            Text(R(503, 300, 252, 36), "じぶんの［残{のこ}］りHP", 18, muted);
            Text(R(503, 336, 252, 36), "［相手{あいて}］の［残{のこ}］りHP", 18, muted);
            Text(R(503, 372, 252, 36), "バトル［時間{じかん}］", 18, muted);
            CompareBars(R(760, 300, 355, 36), first.PlayerHp, second?.PlayerHp, Paramon.Battle.BattleSimulation.MaxHp);
            CompareBars(R(760, 336, 355, 36), first.OpponentHp, second?.OpponentHp, Paramon.Battle.BattleSimulation.MaxHp);
            CompareBars(R(760, 372, 355, 36), first.Time, second?.Time, Mathf.Max(first.Time, second?.Time ?? 0), "［秒{びょう}］");

            int changed = 0;
            for (int i = 0; i < GameCopy.Settings.Length; i++)
            {
                var item = GameCopy.Settings[i];
                bool different = second != null && !Mathf.Approximately(item.Get(first.Settings), item.Get(second.Settings));
                if (different)
                    changed++;
                float y = 421 + i * 33;
                if (different)
                    Fill(R(492, y, 651, 31), new Color(.28f, .26f, .39f));
                Text(R(502, y, 238, 32), item.Name, 17, different ? gold : muted);
                CompareValue(R(760, y, 355, 32), item.Format(item.Get(first.Settings)),
                    second == null ? "" : item.Format(item.Get(second.Settings)), different);
            }
            string note = second == null ? "もう1［件{けん}］［保存{ほぞん}］すると［比{くら}］べられる。" :
                first.Multiplayer || second.Multiplayer || first.Enemy != second.Enemy || first.Seed != second.Seed
                    ? "［条件{じょうけん}］が［違{ちが}］う。［同{おな}］じ［相手{あいて}］でも［試{ため}］そう。"
                    : "［変{か}］えた［設定{せってい}］は " + changed + "［個{こ}］。HPと［時間{じかん}］の［差{さ}］を［見{み}］よう。";
            Text(R(501, 764, 623, 43), note, 18, mint, false, true);
        }

        private void CompareBars(Rect area, float first, float? second, float max, string unit = "")
        {
            string format = unit.Length == 0 ? "0" : "0.0";
            CompareValue(area, first.ToString(format) + unit, second.HasValue ? second.Value.ToString(format) + unit : "");
            Fill(R(area.x + 68, area.y + 15, 88, 8), ink);
            Fill(R(area.x + 68, area.y + 15, 88 * Mathf.Clamp01(first / max), 8), mint);
            if (second.HasValue)
            {
                Fill(R(area.center.x + 68, area.y + 15, 88, 8), ink);
                Fill(R(area.center.x + 68, area.y + 15, 88 * Mathf.Clamp01(second.Value / max), 8), pink);
            }
        }

        private void CompareValue(Rect area, string first, string second, bool changed = false)
        {
            Text(R(area.x, area.y, area.width / 2, area.height), first, 19, changed ? gold : white);
            Text(R(area.center.x, area.y, area.width / 2, area.height), second, 19, changed ? gold : white);
        }
    }
}
