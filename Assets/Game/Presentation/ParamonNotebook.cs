using System;
using System.Collections.Generic;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    [Serializable]
    private sealed class LegacySettings
    {
        public float ChargeTime;
        public float BurstShots;
        public float InterruptThreshold;
        public float GuardThreshold;
        public float DodgeThreshold;
        public float GuardDuration;
        public float HealStart;
        public float HealEnd;
        public float RefillStart;
        public float RefillEnd;

        public string[] Values() => new[] { ChargeTime.ToString("0.0") + "［秒{びょう}］",
                                            BurstShots.ToString("0") + "［発{はつ}］",
                                            InterruptThreshold.ToString("0%"),
                                            GuardThreshold.ToString("0%"),
                                            DodgeThreshold.ToString("0%"),
                                            GuardDuration.ToString("0.0") + "［秒{びょう}］",
                                            HealStart.ToString("0%"),
                                            HealEnd.ToString("0%"),
                                            RefillStart.ToString("0%"),
                                            RefillEnd.ToString("0%") };
    }

    [Serializable]
    private sealed class LegacyProfile
    {
        public LegacySettings Settings;
    }

    [Serializable]
    private sealed class LegacyNotebook
    {
        public List<LegacyProfile> Entries;
    }

    private static readonly string[] LegacyNames = {
        "チャージ［時間{じかん}］",           "［連射数{れんしゃすう}］",
        "チャージ［中断{ちゅうだん}］",       "ガードの［目安{めやす}］",
        "［回避{かいひ}］の［目安{めやす}］", "ガード［時間{じかん}］",
        "［回復開始{かいふくかいし}］",       "［回復終了{かいふくしゅうりょう}］",
        "［補充開始{ほじゅうかいし}］",       "［補充終了{ほじゅうしゅうりょう}］"
    };

    private static Notebook LoadNotebook()
    {
        if (!PlayerPrefs.HasKey(HistoryKey))
            return new Notebook();
        string json = PlayerPrefs.GetString(HistoryKey);
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "null")
            return new Notebook();
        var current = JsonUtility.FromJson<Notebook>(json);
        if (current.Entries == null || current.Entries.Count == 0)
            return new Notebook();
        var previous = JsonUtility.FromJson<LegacyNotebook>(json);
        for (int index = 0; index < current.Entries.Count; index++)
        {
            var entry = current.Entries[index];
            if (entry.Version == 0)
            {
                entry.Legacy = previous.Entries[index].Settings;
                entry.Version = 1;
            }
        }
        return current;
    }

    private void History()
    {
        Panel(R(33, 126, 417, 697));
        Panel(R(470, 126, 697, 697));
        var records = notebook.Entries;
        if (records.Count == 0)
        {
            Text(R(54, 165, 375, 137), "まだ［保存{ほぞん}］したバトルがないよ。", 29, orange, true);
            Text(
                R(507, 252, 623, 210),
                "バトルの［結果{けっか}］を［保存{ほぞん}］して、\n［設定{せってい}］や［残{のこ}］りHPを［比{くら}］べよう。",
                33, white, true, true);
            return;
        }

        Text(R(55, 143, 371, 53), "［保存{ほぞん}］したバトル " + records.Count + "［件{けん}］", 25, orange,
             false, true);
        for (int i = historyOffset; i < Mathf.Min(records.Count, historyOffset + 5); i++)
        {
            var record = records[i];
            float y = 208 + (i - historyOffset) * 108;
            Fill(R(54, y, 375, 95), ink);
            Text(R(68, y + 3, 164, 34), record.Date, 18, muted);
            Text(R(68, y + 36, 206, 53), record.Opponent, 16, OutcomeColor(record.Outcome), false, true);
            if (Button(R(281, y + 19, 61, 55), "A", i == firstRecord ? orange : null, 24))
            {
                if (secondRecord == i)
                    secondRecord = firstRecord;
                firstRecord = i;
            }
            if (Button(R(353, y + 19, 61, 55), "B", i == secondRecord ? coral : null, 24, records.Count > 1))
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
        Text(R(497, 143, 633, 55), second != null ? "バトルの［比較{ひかく}］" : "バトルの［記録{きろく}］",
             32, white, false, true);
        Text(R(510, 203, 278, 81), "A　" + first.Opponent + "\n" + Outcome(first.Outcome), 25, orange, false,
             true);
        if (second != null)
            Text(R(809, 203, 300, 81), "B　" + second.Opponent + "\n" + Outcome(second.Outcome), 25, coral,
                 false, true);
        Text(R(503, 300, 252, 36), "じぶんの［残{のこ}］りHP", 18, muted);
        Text(R(503, 336, 252, 36), "［相手{あいて}］の［残{のこ}］りHP", 18, muted);
        Text(R(503, 372, 252, 36), "バトル［時間{じかん}］", 18, muted);
        CompareBars(R(760, 300, 355, 36), first.PlayerHp, second?.PlayerHp,
                    Paramon.Battle.BattleSimulation.MaxHp);
        CompareBars(R(760, 336, 355, 36), first.OpponentHp, second?.OpponentHp,
                    Paramon.Battle.BattleSimulation.MaxHp);
        CompareBars(R(760, 372, 355, 36), first.Time, second?.Time, Mathf.Max(first.Time, second?.Time ?? 0),
                    "［秒{びょう}］");

        bool legacy = first.Version == 1;
        bool mixed = second != null && (second.Version == 1) != legacy;
        string[] oldA = legacy ? first.Legacy.Values() : null;
        string[] oldB = legacy && !mixed ? second?.Legacy.Values() : null;
        int changed = 0;
        for (int i = 0; i < GameCopy.Settings.Length; i++)
        {
            var item = GameCopy.Settings[i];
            string firstValue = legacy ? oldA[i] : item.Format(first.Settings.GetValue(i));
            string secondValue = second == null || mixed ? ""
                                 : legacy                ? oldB[i]
                                                         : item.Format(second.Settings.GetValue(i));
            bool different = secondValue.Length > 0 && firstValue != secondValue;
            if (different)
                changed++;
            float y = 421 + i * 29;
            if (different)
                Fill(R(492, y, 651, 28), new Color32(70, 49, 34, 255));
            Text(R(502, y, 244, 29), legacy ? LegacyNames[i] : item.Name, 15, different ? gold : muted);
            CompareValue(R(760, y, 355, 29), firstValue, secondValue, different);
        }

        if (Button(R(503, 721, 234, 40), GameCopy.Metrics[historyMetric] + "  〉", null, 15))
            historyMetric = historyMetric == GameCopy.Metrics.Length - 1 ? 3 : historyMetric + 1;
        CompareValue(R(760, 720, 355, 40), HistoryMetric(first, historyMetric),
                     HistoryMetric(second, historyMetric));

        string note = mixed ? "この2［件{けん}］は［設定{せってい}］の［項目{こうもく}］が［違{ちが}］うよ。"
                      : second == null ? "もう1［件{けん}］［保存{ほぞん}］すると［比{くら}］べられる。"
                      : first.Multiplayer || second.Multiplayer || first.Enemy != second.Enemy ||
                              first.Seed != second.Seed
                          ? "［相手{あいて}］やバトルのはじまりが［違{ちが}］うよ。"
                          : "［違{ちが}］う［設定{せってい}］は " + changed + "［個{こ}］。";
        Text(R(501, 772, 623, 36), historyMetric == 5 ? GameCopy.DodgeRateHelp : note, 17, orange, false, true);
    }

    private static string HistoryMetric(Record record, int metric)
    {
        if (record == null)
            return "";
        if (metric == 1)
            return GameCopy.MetricValue(metric, record.PlayerHp);
        if (metric == 2)
            return GameCopy.MetricValue(metric, record.Time);
        return record.Metrics?.Length == GameCopy.Metrics.Length
                   ? GameCopy.MetricValue(metric, record.Metrics[metric])
                   : "―";
    }

    private void CompareBars(Rect area, float first, float? second, float max, string unit = "")
    {
        string format = unit.Length == 0 ? "0" : "0.0";
        CompareValue(area, first.ToString(format) + unit,
                     second.HasValue ? second.Value.ToString(format) + unit : "");
        Fill(R(area.x + 68, area.y + 15, 88, 8), ink);
        Fill(R(area.x + 68, area.y + 15, 88 * Mathf.Clamp01(first / max), 8), orange);
        if (second.HasValue)
        {
            Fill(R(area.center.x + 68, area.y + 15, 88, 8), ink);
            Fill(R(area.center.x + 68, area.y + 15, 88 * Mathf.Clamp01(second.Value / max), 8), coral);
        }
    }

    private void CompareValue(Rect area, string first, string second, bool changed = false)
    {
        Text(R(area.x, area.y, area.width / 2, area.height), first, 19, changed ? gold : white);
        Text(R(area.center.x, area.y, area.width / 2, area.height), second, 19, changed ? gold : white);
    }
}
}
