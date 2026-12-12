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

    private bool historyChangesOnly;

    private void History()
    {
        Panel(R(28, 124, 361, 698));
        Panel(R(412, 124, 760, 698));
        var records = notebook.Entries;
        Text(R(48, 141, 317, 46), "バトルの［記録{きろく}］  " + records.Count + "［件{けん}］", 25, white,
             false, true);
        if (records.Count == 0)
        {
            Badge(R(681, 186, 216, 216), HomeIcon.Notebook);
            Text(R(436, 414, 710, 74), "まだ［保存{ほぞん}］したバトルがないよ。", 34, orange, true, true);
            Text(R(436, 505, 710, 100),
                 "バトルをすると、ここで［設定{せってい}］や［成績{せいせき}］を［比{くら}］べられるよ。", 25,
                 muted, true);
            if (Button(R(555, 641, 474, 90), "ひとりでバトル", orange, 31))
            {
                returnFromEnemies = returnFromHistory;
                Go(Page.Enemies);
            }
            return;
        }

        for (int index = historyOffset; index < Mathf.Min(records.Count, historyOffset + 5); index++)
        {
            var record = records[index];
            float y = 202 + (index - historyOffset) * 108;
            Plate(R(46, y, 325, 96), ink, 14);
            Text(R(57, y + 5, 61, 34), "#" + (records.Count - index), 19, gold, false, true);
            Text(R(119, y + 5, 121, 34), record.Date, 17, muted);
            Plate(R(47, y + 16, 5, 64), OutcomeColor(record.Outcome), 2);
            Text(R(57, y + 41, 183, 49), record.Opponent, 19, white, false, true);
            if (Button(R(246, y + 23, 48, 49), "A", index == firstRecord ? orange : null, 23))
            {
                if (secondRecord == index)
                    secondRecord = firstRecord;
                firstRecord = index;
            }
            if (Button(R(308, y + 23, 48, 49), "B", index == secondRecord ? aqua : null, 23,
                       records.Count > 1))
            {
                if (firstRecord == index)
                    firstRecord = secondRecord;
                secondRecord = index;
            }
        }
        if (Button(R(46, 754, 76, 48), "〈", null, 22, historyOffset > 0))
            historyOffset -= 5;
        if (Button(R(295, 754, 76, 48), "〉", null, 22, historyOffset + 5 < records.Count))
            historyOffset += 5;
        Text(R(135, 754, 147, 48), $"{historyOffset / 5 + 1} / {(records.Count + 4) / 5}", 19, muted, true);

        var first = records[firstRecord];
        var second = records.Count > 1 ? records[secondRecord] : null;
        if (returnFromHistory != Page.Result || !networkBattle)
        {
            if (Button(R(569, 30, 293, 68), "Aの［設定{せってい}］で［調整{ちょうせい}］", orange, 23,
                       first.Version == ProfileVersion))
                LoadSettings(first.Settings);
            if (Button(R(878, 30, 293, 68), "Bの［設定{せってい}］で［調整{ちょうせい}］", aqua, 23,
                       second?.Version == ProfileVersion))
                LoadSettings(second.Settings);
        }
        Text(R(434, 138, 246, 65), second != null ? "バトルの［比較{ひかく}］" : "バトルの［記録{きろく}］",
             25, white, false, true);
        HistoryOpponent(R(684, 143, 218, 82), first, "A", orange);
        if (second != null)
            HistoryOpponent(R(917, 143, 232, 82), second, "B", aqua);

        Rect numbers = R(696, 232, 447, 37);
        Text(R(435, numbers.y, 251, numbers.height), "じぶんの［残{のこ}］りHP", 20, muted);
        CompareBars(numbers, first.PlayerHp, second?.PlayerHp, Paramon.Battle.BattleSimulation.MaxHp);
        numbers.y += 38;
        Text(R(435, numbers.y, 251, numbers.height), "［相手{あいて}］の［残{のこ}］りHP", 20, muted);
        CompareBars(numbers, first.OpponentHp, second?.OpponentHp, Paramon.Battle.BattleSimulation.MaxHp);
        numbers.y += 38;
        Text(R(435, numbers.y, 251, numbers.height), "バトル［時間{じかん}］", 20, muted);
        CompareBars(numbers, first.Time, second?.Time, Mathf.Max(first.Time, second?.Time ?? 0),
                    "［秒{びょう}］");

        if (Button(R(435, 350, 244, 43), GameCopy.Metrics[historyMetric] + "  〉", null, 18))
            historyMetric = historyMetric == GameCopy.Metrics.Length - 1 ? 3 : historyMetric + 1;
        CompareValue(R(696, 350, 447, 43), HistoryMetric(first, historyMetric),
                     HistoryMetric(second, historyMetric));

        bool legacy = first.Version == 1;
        bool mixed = second != null && (second.Version == 1) != legacy;
        string[] oldA = legacy ? first.Legacy.Values() : null;
        string[] oldB = legacy && !mixed ? second?.Legacy.Values() : null;
        int changed = 0;
        int shown = 0;
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            var item = GameCopy.Settings[index];
            string firstValue = legacy ? oldA[index] : item.Format(first.Settings.GetValue(index));
            string secondValue = second == null || mixed ? ""
                                 : legacy                ? oldB[index]
                                                         : item.Format(second.Settings.GetValue(index));
            bool different = secondValue.Length > 0 && firstValue != secondValue;
            if (different)
                changed++;
            if (historyChangesOnly && second != null && !mixed && !different)
                continue;
            float y = 450 + shown++ * 32;
            if (different)
                Plate(R(426, y, 735, 30), new Color32(85, 57, 41, 255), 7);
            Text(R(434, y, 251, 31), legacy ? LegacyNames[index] : item.Name, 18, different ? gold : muted);
            CompareValue(R(696, y, 447, 31), firstValue, secondValue, different);
        }
        string heading = second == null || mixed
                             ? "［設定{せってい}］"
                             : "［変{か}］えた［設定{せってい}］  " + changed + "［個{こ}］";
        Text(R(435, 403, 426, 43), heading, 23, changed > 0 ? gold : white, false, true);
        if (second != null && !mixed &&
            Button(R(906, 403, 244, 43),
                   historyChangesOnly ? "すべての［設定{せってい}］" : "［違{ちが}］う［設定{せってい}］だけ",
                   historyChangesOnly ? gold : null, 19))
            historyChangesOnly = !historyChangesOnly;
        if (shown == 0)
            Text(R(435, 460, 707, 46), "2［件{けん}］の［設定{せってい}］は［同{おな}］じだよ。", 21, muted);

        string note = mixed ? "この2［件{けん}］は［設定{せってい}］の［項目{こうもく}］が［違{ちが}］うよ。"
                      : second == null ? "もう1［件{けん}］あると［比{くら}］べられるよ。"
                      : first.Multiplayer || second.Multiplayer || first.Enemy != second.Enemy ||
                              first.Seed != second.Seed
                          ? "［相手{あいて}］とはじまりがそろっていないよ。"
                          : "［相手{あいて}］とはじまりが［同{おな}］じバトルだよ。";
        Text(R(435, 775, 710, 39), historyMetric == 5 ? GameCopy.DodgeRateHelp : note, 19, muted);
    }

    private void HistoryOpponent(Rect area, Record record, string marker, Color color)
    {
        Plate(area, ink, 15);
        Plate(R(area.x + 10, area.y + 10, 35, 34), color, 10);
        Text(R(area.x + 10, area.y + 8, 35, 38), marker, 22, ink, true, true);
        Text(R(area.x + 53, area.y + 3, area.width - 61, 43), record.Opponent, 18, white, false, true);
        Text(R(area.x + 53, area.y + 43, area.width - 61, 36), Outcome(record.Outcome), 22,
             OutcomeColor(record.Outcome), false, true);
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
        string format = unit.Length == 0 ? "0.#" : "0.0";
        CompareValue(area, first.ToString(format) + unit,
                     second.HasValue ? second.Value.ToString(format) + unit : "");
        const float barWidth = 103;
        if (max > 0)
        {
            Plate(R(area.x + 106, area.y + 15, barWidth, 8), ink, 4);
            if (first > 0)
                Plate(R(area.x + 106, area.y + 15, barWidth * Mathf.Clamp01(first / max), 8), orange, 4);
            if (second.HasValue)
            {
                Plate(R(area.center.x + 106, area.y + 15, barWidth, 8), ink, 4);
                if (second.Value > 0)
                    Plate(
                        R(area.center.x + 106, area.y + 15, barWidth * Mathf.Clamp01(second.Value / max), 8),
                        aqua, 4);
            }
        }
    }

    private void CompareValue(Rect area, string first, string second, bool changed = false)
    {
        Text(R(area.x, area.y, area.width / 2, area.height), first, 19, changed ? gold : white);
        Text(R(area.center.x, area.y, area.width / 2, area.height), second, 19, changed ? gold : white);
    }
}
}
