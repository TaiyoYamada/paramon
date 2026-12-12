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

        public float[] Values() => new[] { ChargeTime,     BurstShots,    InterruptThreshold, GuardThreshold,
                                           DodgeThreshold, GuardDuration, HealStart,          HealEnd,
                                           RefillStart,    RefillEnd };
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
    private bool largeSettings;

    private void History()
    {
        Panel(R(28, 124, 343, 698));
        Panel(R(388, 124, 784, 698));
        var records = notebook.Entries;
        Text(R(48, 141, 303, 46), "バトルの［記録{きろく}］  " + records.Count + "［件{けん}］", 25, white,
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
            bool selectedA = index == firstRecord;
            bool selectedB = records.Count > 1 && index == secondRecord;
            Rect card = R(46, y, 307, 96);
            if (selectedA || selectedB)
                Plate(card, selectedA ? orange : aqua, 14);
            Plate(Inset(card, 3), ink, 11);
            Text(R(59, y + 4, 61, 31), "#" + (records.Count - index), 20, white, false, true);
            Text(R(123, y + 4, 118, 31), record.Date, 16, muted);
            Color outcome = OutcomeColor(record.Outcome);
            Plate(R(253, y + 6, 88, 28), new Color(outcome.r, outcome.g, outcome.b, .13f), 6);
            Text(R(256, y + 6, 82, 28), Outcome(record.Outcome), 17, outcome, true, true);
            HistoryOpponentName(R(59, y + 35, 160, 54), record);
            if (Button(R(224, y + 39, 57, 51), "A", selectedA ? orange : null, 24))
            {
                if (secondRecord == index)
                    secondRecord = firstRecord;
                firstRecord = index;
            }
            if (Button(R(286, y + 39, 57, 51), "B", selectedB ? aqua : null, 24, records.Count > 1))
            {
                if (firstRecord == index)
                    firstRecord = secondRecord;
                secondRecord = index;
            }
        }
        if (Button(R(46, 754, 76, 48), "〈", null, 22, historyOffset > 0))
            historyOffset -= 5;
        if (Button(R(277, 754, 76, 48), "〉", null, 22, historyOffset + 5 < records.Count))
            historyOffset += 5;
        Text(R(132, 754, 135, 48), $"{historyOffset / 5 + 1} / {(records.Count + 4) / 5}", 19, muted, true);

        var first = records[firstRecord];
        var second = records.Count > 1 ? records[secondRecord] : null;
        if (returnFromHistory != Page.Result || !networkBattle)
        {
            if (Button(R(569, 30, 293, 68), "Aの［設定{せってい}］で［調整{ちょうせい}］", orange, 23,
                       first.Version == ProfileVersion))
                LoadSettings(first.Settings, records.Count - firstRecord);
            if (Button(R(878, 30, 293, 68), "Bの［設定{せってい}］で［調整{ちょうせい}］", aqua, 23,
                       second?.Version == ProfileVersion))
                LoadSettings(second.Settings, records.Count - secondRecord);
        }
        Text(R(409, 140, 239, 39), "バトルの［結果{けっか}］", 25, white, false, true);
        if (second != null && !first.Multiplayer && !second.Multiplayer &&
            first.Version == ProfileVersion && second.Version == ProfileVersion)
        {
            bool sameOpponent = first.Enemy == second.Enemy && first.Opponent == second.Opponent;
            string opponent = sameOpponent ? "［同{おな}］じ" : "ちがう";
            string seed = first.Seed == second.Seed ? "［同{おな}］じ" : "ちがう";
            var key = R(403, 177, 249, 52);
            if (Press(key))
                Go(Page.Conditions);
            Rect face = Key(key, slate, Down(key));
            Text(R(face.x, face.y, 108, face.height), "［相手{あいて}］ " + opponent, 17, white, true, true);
            Text(R(face.x + 108, face.y, 119, face.height), "シード " + seed, 17, white, true, true);
            NavigationIcon(R(face.xMax - 19, face.center.y - 10, 20, 20), 3, white);
        }
        else
            Text(R(409, 177, 244, 51), HistoryConditions(first, second), 17, muted);
        HistoryOpponent(R(660, 140, 236, 83), first, records.Count - firstRecord, "A", orange);
        if (second != null)
            HistoryOpponent(R(909, 140, 236, 83), second, records.Count - secondRecord, "B", aqua);

        if (Button(R(386, 30, 169, 68), largeSettings ? "グラフにもどる" : "［設定{せってい}］を［拡大{かくだい}］",
                   largeSettings ? gold : null, 21))
            largeSettings = !largeSettings;
        if (!largeSettings)
        {
            const float resultX = 670;
            const float resultSpacing = 249;
            float maxHp = Paramon.Battle.BattleSimulation.MaxHp;
            Text(R(409, 230, 243, 29), "じぶんの［残{のこ}］りHP", 18, muted);
            HistoryBar(R(resultX, 230, 213, 29), first.PlayerHp, maxHp, orange);
            if (second != null)
                HistoryBar(R(resultX + resultSpacing, 230, 213, 29), second.PlayerHp, maxHp, aqua);
            Text(R(409, 264, 243, 29), "［相手{あいて}］の［残{のこ}］りHP", 18, muted);
            HistoryBar(R(resultX, 264, 213, 29), first.OpponentHp, maxHp, orange);
            if (second != null)
                HistoryBar(R(resultX + resultSpacing, 264, 213, 29), second.OpponentHp, maxHp, aqua);
            Text(R(409, 298, 243, 29), "バトル［時間{じかん}］", 18, muted);
            float maxTime = Mathf.Max(first.Time, second?.Time ?? 0);
            HistoryBar(R(resultX, 298, 213, 29), first.Time, maxTime, orange, "［秒{びょう}］");
            if (second != null)
                HistoryBar(R(resultX + resultSpacing, 298, 213, 29), second.Time, maxTime, aqua,
                           "［秒{びょう}］");
    
            if (Button(R(409, 329, 243, 46), GameCopy.Metrics[historyMetric] + "  〉", null, 18))
                historyMetric = historyMetric == GameCopy.Metrics.Length - 1 ? 3 : historyMetric + 1;
            Text(R(resultX, 331, 213, 40), HistoryMetric(first, historyMetric), 21, white, false, true);
            if (second != null)
                Text(R(resultX + resultSpacing, 331, 213, 40), HistoryMetric(second, historyMetric), 21, white,
                     false, true);
        }

        float heading = largeSettings ? 230 : 377;
        float rowHeight = largeSettings ? 50 : 35;
        int labelSize = largeSettings ? 26 : 20;
        bool legacy = first.Version == 1;
        bool mixed = second != null && (second.Version == 1) != legacy;
        bool comparable = second != null && !mixed;
        float[] oldA = legacy ? first.Legacy.Values() : null;
        float[] oldB = legacy && comparable ? second.Legacy.Values() : null;
        int changed = 0;
        int shown = 0;
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            var item = GameCopy.Settings[index];
            float valueA = legacy ? oldA[index] : first.Settings.GetValue(index);
            float valueB = comparable ? legacy ? oldB[index] : second.Settings.GetValue(index) : 0;
            bool ratio = legacy && index != 0 && index != 1 && index != 5;
            int digits = legacy ? index == 0 || index == 5 ? 1 : 0 : item.Digits;
            string format = digits == 1 ? "0.0" : "0";
            string unit = legacy ? ratio ? "%" : index == 1 ? "［発{はつ}］" : "［秒{びょう}］" : item.Unit;
            int scale = ratio ? 100 : 1;
            decimal displayA = Math.Round((decimal)valueA * scale, digits, MidpointRounding.AwayFromZero);
            decimal displayB = Math.Round((decimal)valueB * scale, digits, MidpointRounding.AwayFromZero);
            decimal delta = displayA - displayB;
            bool different = comparable && delta != 0;
            if (different)
                changed++;
            if (historyChangesOnly && comparable && !different)
                continue;

            float y = heading + 46 + shown++ * rowHeight;
            float center = y + rowHeight * .5f;
            Color background = different        ? new Color32(82, 54, 36, 255)
                               : index % 2 == 0 ? new Color32(16, 21, 31, 158)
                                                : new Color32(16, 21, 31, 84);
            Plate(R(402, y, 755, rowHeight - 1), background, 7);
            if (different)
                Plate(R(402, y + 6, 4, rowHeight - 13), gold, 2);
            Text(R(415, y, 295, rowHeight), legacy ? LegacyNames[index] : item.Name, labelSize, different || largeSettings ? white : muted,
                 false, different);
            Text(R(714, y, 93, rowHeight), displayA.ToString(format) + unit, labelSize, white, true, different);
            if (!comparable)
                continue;
            Text(R(821, y, 93, rowHeight), displayB.ToString(format) + unit, labelSize, different ? white : muted, true,
                 different);
            if (different)
            {
                float direction = delta > 0 ? -1 : 1;
                float tip = center + direction * 6;
                Beam(new Vector2(958, center - direction * 6), new Vector2(958, tip), 2, gold);
                Beam(new Vector2(952, center), new Vector2(958, tip), 2, gold);
                Beam(new Vector2(964, center), new Vector2(958, tip), 2, gold);
                string deltaUnit = ratio ? " ポイント" : unit;
                string sign = delta > 0 ? "+" : "-";
                Text(R(973, y, 171, rowHeight), sign + Math.Abs(delta).ToString(format) + deltaUnit, labelSize, gold, false,
                     true);
            }
            else
                Text(R(949, y, 24, rowHeight), "=", 20, muted, true);
        }

        Plate(R(401, heading, 756, 45), ink, 8);
        Text(R(414, heading, 183, 45),
             comparable ? "［設定{せってい}］の［違{ちが}］い  " + changed + "［個{こ}］"
                        : "［設定{せってい}］",
             21, white, false, true);
        if (comparable && Button(R(584, heading, 128, 45), historyChangesOnly ? "すべて" : "［違{ちが}］いだけ",
                                 historyChangesOnly ? gold : null, 18))
            historyChangesOnly = !historyChangesOnly;
        bool aBatch = !string.IsNullOrEmpty(first.Batch);
        bool bBatch = !string.IsNullOrEmpty(second?.Batch);
        bool aNext = comparable && !aBatch && !bBatch && secondRecord == firstRecord + 1;
        bool bNext = comparable && !aBatch && !bBatch && firstRecord == secondRecord + 1;
        string headingA = aNext ? "A ［次{つぎ}］" : bNext ? "A ［前{まえ}］" : "A";
        Text(R(714, heading, 93, 45), headingA, 20, orange, true, true);
        if (comparable)
        {
            string headingB = aNext ? "B ［前{まえ}］" : bNext ? "B ［次{つぎ}］" : "B";
            Text(R(821, heading, 93, 45), headingB, 20, aqua, true, true);
            Text(R(943, heading, 205, 45), "BからAへの［増減{ぞうげん}］", 18, white, false, true);
        }
        if (shown == 0)
            Text(R(415, heading + 53, 717, 46), "2［件{けん}］の［設定{せってい}］は［同{おな}］じだよ。", 22, muted);

        string note;
        if (mixed)
            note = "この2［件{けん}］は［設定{せってい}］の［項目{こうもく}］が［違{ちが}］うよ。";
        else if (aBatch && bBatch)
            note = first.Batch == second.Batch
                       ? "AとBは［同{おな}］じ「まとめて［対戦{たいせん}］」の［記録{きろく}］だよ。"
                       : "AとBは［別{べつ}］の「まとめて［対戦{たいせん}］」の［記録{きろく}］だよ。";
        else if (aBatch || bBatch)
            note = (aBatch ? "A" : "B") + "だけが「まとめて［対戦{たいせん}］」の［記録{きろく}］だよ。";
        else if (aNext || bNext)
            note = (aNext ? "AはB" : "BはA") + "のすぐ［次{つぎ}］の［記録{きろく}］だよ。";
        else
            note = "AとBの［間{あいだ}］に［別{べつ}］の［記録{きろく}］があるよ。";
        if (second != null || (!largeSettings && historyMetric == 5))
            Text(R(409, 775, 741, 34), !largeSettings && historyMetric == 5 ? GameCopy.DodgeRateHelp : note, 18, muted);
    }

    private void HistoryOpponent(Rect area, Record record, int number, string marker, Color color)
    {
        Plate(area, ink, 12);
        Rect badge = R(area.x + 8, area.y + 6, 57, 70);
        Plate(badge, new Color(color.r, color.g, color.b, .14f), 8);
        int styles = GameCopy.Styles.Length;
        bool hasPortrait = record.Version == ProfileVersion && !record.Multiplayer && record.Enemy >= 0 &&
                           record.Enemy < GameCopy.Models.Length * styles &&
                           record.Opponent == GameCopy.EnemyName(record.Enemy);
        if (hasPortrait)
            Portrait(R(badge.x - 1, badge.y - 2, 59, 55), record.Enemy / styles + 1, record.Enemy % styles);
        Rect tab = hasPortrait ? R(badge.x, badge.y + 50, badge.width, 20) : badge;
        Plate(tab, color, 7);
        Text(tab, marker, hasPortrait ? 16 : 30, ink, true, true);
        Text(R(area.x + 76, area.y + 4, 55, 26), "#" + number, 18, color, false, true);
        Text(R(area.x + 139, area.y + 4, 87, 26), Outcome(record.Outcome), 17,
             OutcomeColor(record.Outcome), true, true);
        HistoryOpponentName(R(area.x + 76, area.y + 30, area.width - 86, 51), record);
    }

    private void HistoryOpponentName(Rect area, Record record)
    {
        const string separator = " / ";
        string opponent = record.Opponent;
        int split = record.Multiplayer || string.IsNullOrEmpty(opponent)
                        ? -1
                        : opponent.IndexOf(separator, StringComparison.Ordinal);
        if (split < 0)
        {
            Text(area, opponent, 19, white, false, true);
            return;
        }

        const float nameHeight = 28;
        Text(R(area.x, area.y, area.width, nameHeight), opponent.Substring(0, split), 18, white, false, true);
        Text(R(area.x, area.y + nameHeight, area.width, area.height - nameHeight),
             opponent.Substring(split + separator.Length), 16, muted, false, true);
    }

    private static string HistoryConditions(Record first, Record second)
    {
        if (second == null)
            return "もう1［件{けん}］あると［比{くら}］べられるよ。";
        if (first.Multiplayer != second.Multiplayer)
            return (first.Multiplayer ? "A" : "B") + "だけ\n「みんなでバトル」だよ。";
        if (first.Multiplayer)
            return "どちらも みんなでバトル。\n［相手{あいて}］の［設定{せってい}］はわからないよ。";
        if (first.Version != second.Version)
            return "ゲームの［版{はん}］が［違{ちが}］うよ。";
        return "［前{まえ}］の［版{はん}］の［記録{きろく}］。\nシードは わからないよ。";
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

    private void HistoryBar(Rect area, float value, float max, Color color, string unit = "")
    {
        Text(R(area.x, area.y, 84, area.height), value.ToString(unit.Length == 0 ? "0.#" : "0.0") + unit, 18,
             white, false, true);
        float width = area.width - 92;
        Plate(R(area.x + 92, area.center.y - 4, width, 8), ink, 4);
        if (value > 0 && max > 0)
            Plate(R(area.x + 92, area.center.y - 4, width * Mathf.Clamp01(value / max), 8), color, 4);
    }
}
}
