using System;
using System.Collections.Generic;
using Paramon.Battle;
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

    private static string[] LegacyNames { get; set; }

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

    private bool historyChangesOnly = true;
    private bool largeSettings;

    private Texture2D recordPlates;
    private float pickedA = -1, pickedB = -1;
    private Record mismatchedReplay;

    private void OpenHistoryReplay(Record record)
    {
        var match = Recreate(record);
        if (match == null)
        {
            mismatchedReplay = record;
            return;
        }
        var restore = CaptureBattleState();
        result = match;
        latest = record;
        recordedPeerOutfit = record.HasOpponentSettings ? player.Outfit : null;
        networkBattle = localSecond = false;
        saved = true;
        Go(Page.Replay, restore);
    }

    private void History()
    {
        Panel(R(28, 124, 343, 698));
        Panel(R(388, 124, 784, 698));
        var records = notebook.Entries;
        bool canChangeSettings = returnFromHistory != Page.Result || !networkBattle;
        Text(R(48, 141, 171, 46), L.T("notebook.battle_log") + records.Count + L.T("notebook.saved"), 18,
             white, false, true);
        if (Button(R(221, 141, 132, 48), L.T("dqn.generations"), slate, 17,
                   canChangeSettings && player.Generations.Count > 0))
        {
            if (SelectedGeneration == null)
                generationIndex = player.Generations.Count - 1;
            comparing = true;
            Go(Page.Learning);
            return;
        }
        if (records.Count == 0)
        {
            Badge(R(681, 186, 216, 216), ButtonIcon.Notebook);
            Text(R(436, 414, 710, 74), L.T("notebook.no_battles_saved_yet"), 34, orange, true, true);
            Text(R(436, 505, 710, 100), L.T("notebook.play_a_battle_to_compare"), 25, muted, true);
            if (Button(R(555, 641, 474, 90), L.T("homeart.practice"), orange, 31))
            {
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
            if (Event.current.type == EventType.Repaint)
            {
                recordPlates ??= Resources.Load<Texture2D>("Records");
                int row = selectedA ? 2 : selectedB ? 1 : 0;
                float age = Time.unscaledTime - (selectedA ? pickedA : pickedB);
                if (row != 0 && age < .18f)
                {
                    float flash = 1 - age / .18f;
                    Color color = selectedA ? orange : aqua;
                    Plate(Inset(card, -3 * flash), new Color(color.r, color.g, color.b, flash), 11);
                }
                GUI.DrawTextureWithTexCoords(card, recordPlates, R(0, row / 3f, 1, 1f / 3));
                var face = R(57, y + 46, 38, 38);
                if (CurrentEnemy(record))
                    Portrait(face, record.Enemy + 1);
                else
                    Badge(face, record.Multiplayer ? ButtonIcon.Players : ButtonIcon.Notebook);
            }
            Text(R(59, y + 7, 61, 31), "#" + (records.Count - index), 20, white, false, true);
            Text(R(123, y + 7, 118, 31), record.Date, 16, muted);
            Color outcome = OutcomeColor(record.Outcome);
            Plate(R(253, y + 8, 88, 28), ink, 6);
            Text(R(256, y + 8, 82, 28), Outcome(record.Outcome), 17, outcome, true, true);
            HistoryOpponentName(R(100, y + 37, records.Count > 1 ? 102 : 225, 52), record);
            if (records.Count == 1)
                continue;
            if (Button(R(276, y + 36, 69, 57), L.T("history.right"), selectedA ? orange : null, 19))
            {
                if (secondRecord == index)
                {
                    secondRecord = firstRecord;
                    pickedB = Time.unscaledTime;
                }
                firstRecord = index;
                pickedA = Time.unscaledTime;
            }
            if (Button(R(205, y + 36, 69, 57), L.T("history.left"), selectedB ? aqua : null, 19))
            {
                if (firstRecord == index)
                {
                    firstRecord = secondRecord;
                    pickedA = Time.unscaledTime;
                }
                secondRecord = index;
                pickedB = Time.unscaledTime;
            }
        }
        if (Button(R(46, 754, 76, 48), "", enabled: historyOffset > 0, symbol: ButtonIcon.PreviousPage))
            historyOffset -= 5;
        if (Button(R(277, 754, 76, 48), "", enabled: historyOffset + 5 < records.Count,
                   symbol: ButtonIcon.NextPage))
            historyOffset += 5;
        Text(R(132, 754, 135, 48), $"{historyOffset / 5 + 1} / {(records.Count + 4) / 5}", 19, muted, true);

        var first = records[firstRecord];
        var second = records.Count > 1 ? records[secondRecord] : null;
        bool learned = first.Settings?.HasBrain == true || second?.Settings?.HasBrain == true;
        bool mirror = first.HasOpponentSettings || second?.HasOpponentSettings == true;
        string right = "#" + (records.Count - firstRecord);
        string left = "#" + (records.Count - secondRecord);
        float columnA = second == null ? 660 : 909;
        const float columnB = 660;
        int load = -1;
        if (canChangeSettings)
        {
            if (Button(R(second == null ? 569 : 878, 30, 293, 68), L.F("history.use", right), orange, 22,
                       first.Version == ProfileVersion))
                load = firstRecord;
            if (second != null && Button(R(569, 30, 293, 68), L.F("history.use", left), aqua, 22,
                                         second.Version == ProfileVersion))
                load = secondRecord;
        }
        Text(R(409, 140, 239, 39), L.T("match.battle_results"), 25, white, false, true);
        bool haveOpponents = CurrentEnemy(first) && CurrentEnemy(second);
        if (haveOpponents && !learned)
        {
            bool sameOpponent = first.Enemy == second.Enemy;
            Text(R(409, 177, 244, 51),
                 L.T(sameOpponent ? "match.same_opponent" : "notebook.different_opponents"), 17, muted);
        }
        else if ((mirror || learned) && CanRecreate(first) && CanRecreate(second))
        {
            if (Button(R(403, 177, 249, 52), L.T("timeline.open"), slate, 17))
            {
                OpenTimeline(-1);
                return;
            }
        }
        else if (!mirror)
            Text(R(409, 177, 244, 51), HistoryConditions(first, second, left, right), 17, muted);
        HistoryFighter(R(columnA, 140, 236, 83), first, right, orange);
        if (second != null)
            HistoryFighter(R(columnB, 140, 236, 83), second, left, aqua);

        if (Button(R(386, 30, 169, 68), largeSettings ? L.T("notebook.back_to_chart") : L.T("history.zoom"),
                   largeSettings ? gold : null, 21))
            largeSettings = !largeSettings;
        if (!largeSettings)
        {
            float maxHp = Paramon.Battle.BattleSimulation.MaxHp;
            Text(R(409, 230, 243, 29), L.T("notebook.your_hp_left"), 18, muted);
            HistoryBar(R(columnA + 10, 230, 213, 29), first.PlayerHp, maxHp, orange);
            if (second != null)
                HistoryBar(R(columnB + 10, 230, 213, 29), second.PlayerHp, maxHp, aqua);
            Text(R(409, 264, 243, 29), L.T("notebook.opponent_hp_left"), 18, muted);
            HistoryBar(R(columnA + 10, 264, 213, 29), first.OpponentHp, maxHp, orange);
            if (second != null)
                HistoryBar(R(columnB + 10, 264, 213, 29), second.OpponentHp, maxHp, aqua);
            Text(R(409, 298, 243, 29), L.T("notebook.battle_time"), 18, muted);
            float maxTime = Mathf.Max(first.Time, second?.Time ?? 0);
            HistoryBar(R(columnA + 10, 298, 213, 29), first.Time, maxTime, orange, L.T("combat.s"));
            if (second != null)
                HistoryBar(R(columnB + 10, 298, 213, 29), second.Time, maxTime, aqua, L.T("combat.s"));

            if (Button(R(409, 329, 243, 46), GameCopy.Metrics[historyMetric], null, 18,
                       symbol: ButtonIcon.NextPage))
                historyMetric = historyMetric == GameCopy.Metrics.Length - 1 ? 3 : historyMetric + 1;
            Text(R(columnA + 10, 331, 213, 40), HistoryMetric(first, historyMetric), 21, white, false, true);
            if (second != null)
                Text(R(columnB + 10, 331, 213, 40), HistoryMetric(second, historyMetric), 21, white, false,
                     true);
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
        int changedIndex = -1;
        if (comparable)
        {
            for (int index = 0; index < GameCopy.Settings.Length; index++)
            {
                if (DisplayValue(index, false) != DisplayValue(index, true))
                {
                    changed++;
                    changedIndex = index;
                }
            }
        }
        if (load >= 0)
        {
            if (changed == 1)
                setting = changedIndex;
            LoadSettings(records[load].Settings, records.Count - load);
            return;
        }
        if (learned || mirror)
        {
            if (learned)
            {
                int[] firstScores =
                    first.Settings?.HasBrain == true ? Dqn.Personality(first.Settings.Weights) : null;
                int[] secondScores =
                    second?.Settings?.HasBrain == true ? Dqn.Personality(second.Settings.Weights) : null;
                float height = (661 - heading) / 7;
                Text(R(409, heading, 238, height), L.T("history.personality"), 21, white, false, true);
                for (int i = 0; i < 6; i++)
                {
                    float y = heading + (i + 1) * height;
                    Plate(R(401, y, 756, height - 3), ink, 8);
                    Text(R(414, y, 231, height), L.T($"dqn.axis{i}"), 19, white);
                }
                ShowPersonality(columnA, firstScores, right, orange);
                if (second != null)
                    ShowPersonality(columnB, secondScores, left, aqua);

                void ShowPersonality(float x, int[] scores, string label, Color color)
                {
                    if (scores == null)
                    {
                        Text(R(x, heading, 236, height), "―", 20, muted, true);
                        return;
                    }
                    Text(R(x, heading, 236, height), label + "  " + PersonalityName(scores), 19, color, true,
                         true);
                    for (int i = 0; i < scores.Length; i++)
                    {
                        float y = heading + (i + 1) * height;
                        Text(R(x + 10, y, 65, height), scores[i].ToString(), 20, color, false, true);
                        Gauge(R(x + 82, y + height / 2 - 5, 141, 9), scores[i], 100, color);
                    }
                }
            }
            if (CanRecreate(first) &&
                Button(R(columnA, 682, 236, 69), right + "  " + L.T("history.replay"), orange, 22))
            {
                OpenHistoryReplay(first);
                return;
            }
            if (CanRecreate(second) &&
                Button(R(columnB, 682, 236, 69), left + "  " + L.T("history.replay"), aqua, 22))
            {
                OpenHistoryReplay(second);
                return;
            }
            if (mismatchedReplay == first || (second != null && mismatchedReplay == second))
                Text(R(414, 750, 721, 45), L.T("timeline.mismatch"), 18, coral, true);
            return;
        }
        if (!legacy && !mixed && (first.Settings.Trained || second?.Settings?.Trained == true))
        {
            var area = R(401, heading, 756, 766 - heading);
            if (second == null)
                PolicyTable(area, first.Settings, null, right, "");
            else
                PolicyTable(area, second.Settings, first.Settings, left, right, reversed: true);
            return;
        }
        if (historyChangesOnly && changed >= 5 && changed <= 9)
        {
            rowHeight = Mathf.Min(76, Mathf.Floor((773 - (heading + 46)) / changed));
            labelSize = Mathf.Min(32, Mathf.RoundToInt(rowHeight * .56f));
        }
        bool showCards = historyChangesOnly && changed > 0 && changed <= 4 &&
                         first.Version == ProfileVersion && second?.Version == ProfileVersion;
        bool showNoChanges = historyChangesOnly && comparable && changed == 0;
        bool aBatch = !string.IsNullOrEmpty(first.Batch);
        bool bBatch = !string.IsNullOrEmpty(second?.Batch);
        int shown = 0;
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            var item = GameCopy.Settings[index];
            bool ratio = legacy && index != 0 && index != 1 && index != 5;
            string format = Digits(index) == 1 ? "0.0" : "0";
            string unit = legacy ? ratio        ? "%"
                                   : index == 1 ? L.T("notebook.shots")
                                                : L.T("combat.s")
                                 : item.Unit;
            decimal displayA = DisplayValue(index, false);
            decimal displayB = comparable ? DisplayValue(index, true) : 0;
            decimal delta = displayA - displayB;
            bool different = comparable && delta != 0;
            if (historyChangesOnly && comparable && !different)
                continue;

            if (showCards)
            {
                bool single = changed == 1;
                bool timeline =
                    single && haveOpponents && first.Enemy == second.Enemy && first.Seed == second.Seed;
                int rows = changed <= 2 ? 1 : 2;
                float height = rows == 1 ? (largeSettings ? 262 : 220) : (largeSettings ? 204 : 151);
                float top = (heading + 46 + 763 - rows * height - (rows - 1) * 12) / 2;
                if (timeline)
                    top = largeSettings ? 309 : 429;
                float x = single ? 522 : changed == 3 && shown == 2 ? 596 : 402 + shown % 2 * 383;
                Rect card = R(x, top + shown / 2 * (height + 12), single ? 515 : 372, height);
                HistoryChangeCard(card, index, displayB.ToString(format) + unit,
                                  displayA.ToString(format) + unit,
                                  (delta > 0 ? "+" : "-") + Math.Abs(delta).ToString(format) + unit,
                                  second.Settings.GetStep(index), first.Settings.GetStep(index));
                if (timeline)
                {
                    float hp = first.PlayerHp - second.PlayerHp;
                    float duration = first.Time - second.Time;
                    string hpChange = L.T("notebook.your_hp_left") + " " + hp.ToString("+0.#;-0.#;0");
                    string timeChange = L.T("notebook.battle_time") + " " +
                                        duration.ToString("+0.0;-0.0;0.0") + L.T("combat.s");
                    Text(R(426, card.yMax + 5, 707, 46),
                         left + " → " + right + "    " + hpChange + "     " + timeChange, 21, white, true,
                         true);
                    if (Button(R(559, card.yMax + 54, 441, 68), L.T("timeline.open"), gold, 25,
                               symbol: ButtonIcon.NextPage))
                        OpenTimeline(index);
                }
                shown++;
                continue;
            }

            float y = heading + 46 + shown++ * rowHeight;
            float center = y + rowHeight * .5f;
            Color background = different        ? new Color32(82, 54, 36, 255)
                               : index % 2 == 0 ? new Color32(16, 21, 31, 158)
                                                : new Color32(16, 21, 31, 84);
            Plate(R(402, y, 755, rowHeight - 1), background, 7);
            if (different)
                Plate(R(402, y + 6, 4, rowHeight - 13), gold, 2);
            Text(R(415, y, 295, rowHeight), legacy ? LegacyNames[index] : item.Name, labelSize,
                 different || largeSettings ? white : muted, false, different);
            Text(R(second == null ? 714 : 821, y, 93, rowHeight), displayA.ToString(format) + unit, labelSize,
                 white, true, different);
            if (!comparable)
                continue;
            Text(R(714, y, 93, rowHeight), displayB.ToString(format) + unit, labelSize,
                 different ? white : muted, true, different);
            if (different)
            {
                float direction = delta > 0 ? -1 : 1;
                float tip = center + direction * 6;
                Beam(new Vector2(958, center - direction * 6), new Vector2(958, tip), 2, gold);
                Beam(new Vector2(952, center), new Vector2(958, tip), 2, gold);
                Beam(new Vector2(964, center), new Vector2(958, tip), 2, gold);
                string deltaUnit = ratio ? L.T("notebook.points") : unit;
                string sign = delta > 0 ? "+" : "-";
                Text(R(973, y, 171, rowHeight), sign + Math.Abs(delta).ToString(format) + deltaUnit,
                     labelSize, gold, false, true);
            }
            else
                Text(R(949, y, 24, rowHeight), "=", 20, muted, true);
        }

        Plate(R(401, heading, 756, 45), ink, 8);
        Text(R(414, heading, 163, 45),
             comparable ? L.F("notebook.changes", changed) : L.T("notebook.settings"), 21, white, false,
             true);
        if (comparable && Button(R(584, heading, 128, 45),
                                 historyChangesOnly ? L.T("notebook.show_all") : L.T("notebook.changes_only"),
                                 historyChangesOnly ? gold : null, 18))
            historyChangesOnly = !historyChangesOnly;
        if (showCards)
        {
            Text(R(725, heading, 143, 45), left, 21, aqua, true, true);
            Text(R(873, heading, 61, 45), "→", 24, white, true, true);
            Text(R(937, heading, 179, 45), right, 21, orange, true, true);
        }
        else if (!showNoChanges)
        {
            Text(R(second == null ? 714 : 821, heading, 93, 45), right, 20, orange, true, true);
            if (comparable)
            {
                Text(R(714, heading, 93, 45), left, 20, aqua, true, true);
                Text(R(943, heading, 205, 45), L.T("history.delta"), 18, white, false, true);
            }
        }
        if (showNoChanges)
        {
            float top = (heading + 46 + 763 - 156) / 2;
            Plate(R(491, top, 575, 156), slate, 16, graphite);
            Text(R(509, top + 21, 539, 56), L.T("notebook.same_settings_in_both_logs"), 28, white, true,
                 true);
            Text(R(509, top + 85, 539, 45), L.T("notebook.compare_results"), 20, muted, true);
        }

        string note;
        if (mixed)
            note = L.T("notebook.these_logs_use_different_sets");
        else if (changed > 1 && CurrentEnemy(first) && CurrentEnemy(second) && first.Enemy == second.Enemy &&
                 first.Seed == second.Seed)
            note = L.T("notebook.isolate_change");
        else if (aBatch && bBatch)
            note =
                first.Batch == second.Batch ? L.T("history.same_batch") : L.T("notebook.different_batches");
        else if (second != null && (aBatch || bBatch))
            note = (aBatch ? right : left) + L.T("notebook.is_the_only_log_from");
        else
            note = "";
        if (!largeSettings && historyMetric == 5)
            note = GameCopy.DodgeRateHelp;
        if (note.Length > 0)
            Text(R(409, 775, 741, 34), note, 18, muted);

        int Digits(int index) => legacy ? index == 0 || index == 5 ? 1 : 0 : GameCopy.Settings[index].Digits;

        decimal DisplayValue(int index, bool forB)
        {
            float value =
                legacy ? (forB ? oldB : oldA)[index] : (forB ? second : first).Settings.GetValue(index);
            bool ratio = legacy && index != 0 && index != 1 && index != 5;
            return Math.Round((decimal)value * (ratio ? 100 : 1), Digits(index),
                              MidpointRounding.AwayFromZero);
        }
    }

    private void HistoryChangeCard(Rect area, int index, string valueB, string valueA, string change,
                                   int stepB, int stepA)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Panel(area);
        float scale = 1 + (area.height - 151) / 240;
        float top = area.y + (area.height - 143 * scale) / 2;
        float iconSize = Mathf.Round(40 * scale);
        Plate(R(area.x + 16, top + 7 * scale, iconSize, iconSize), ink, 8);
        MoveIcon(R(area.x + 18, top + 7 * scale + 2, iconSize - 4, iconSize - 4), SettingIcons[index]);
        float titleX = area.x + 25 + iconSize;
        Text(R(titleX, top + 3 * scale, area.xMax - titleX - 14, 46 * scale), GameCopy.Settings[index].Name,
             Mathf.RoundToInt(21 * scale), white, false, true);

        float middle = area.center.x;
        float badgeWidth = Mathf.Min(108 * scale, (area.width - 114) / 2);
        float badgeHeight = 40 * scale;
        Rect badgeB = R(area.x + 15, top + 51 * scale, badgeWidth, badgeHeight);
        Rect badgeA = R(area.xMax - 15 - badgeWidth, badgeB.y, badgeWidth, badgeHeight);
        Plate(badgeB, ink, 8);
        Plate(badgeA, ink, 8);
        int valueSize = Mathf.RoundToInt(24 * scale);
        Text(badgeB, valueB, valueSize, aqua, true, true);
        Text(badgeA, valueA, valueSize, orange, true, true);
        float changeWidth = badgeA.x - badgeB.xMax - 8;
        Text(R(middle - changeWidth / 2, badgeB.y, changeWidth, badgeHeight), change,
             Mathf.RoundToInt(22 * scale), white, true, true);

        Rect track = R(area.x + 23, top + 104 * scale, area.width - 46, 26 * scale);
        Plate(track, ink, 7);
        float side = 12 * scale;
        const int steps = Paramon.Battle.BattleSettings.StepCount;
        float interval = (track.width - 2 * side) / (steps - 1);
        float start = track.x + side;
        float xB = start + interval * stepB;
        float xA = start + interval * stepA;
        float y = track.center.y;
        for (int step = 0; step < steps; step++)
        {
            float x = start + step * interval;
            float tick = (step == 0 || step == steps - 1 ? 13 : 8) * scale;
            Plate(R(x - scale, y - tick / 2, 2 * scale, tick), muted, 1);
        }
        if (stepA != stepB)
        {
            float direction = stepA > stepB ? 1 : -1;
            float tip = xA - direction * 7 * scale;
            float wing = 5 * scale;
            Beam(new Vector2(xB, y), new Vector2(tip, y), 3 * scale, white);
            Beam(new Vector2(tip - direction * wing, y - wing), new Vector2(tip, y), 2 * scale, white);
            Beam(new Vector2(tip - direction * wing, y + wing), new Vector2(tip, y), 2 * scale, white);
        }
        Plate(R(xB - 5 * scale, y - 5 * scale, 10 * scale, 10 * scale), aqua, 5 * scale);
        Plate(R(xA - 3 * scale, y - 9 * scale, 6 * scale, 18 * scale), orange, 3 * scale);
    }

    private void HistoryFighter(Rect area, Record record, string number, Color color, bool self = false)
    {
        Plate(area, ink, 12);
        Rect badge = R(area.x + 8, area.y + 6, 57, 70);
        Plate(badge, new Color(color.r, color.g, color.b, .14f), 8);
        if (self || record.HasOpponentSettings)
            Head(badge, self ? player.Outfit : null);
        else if (CurrentEnemy(record))
            Portrait(badge, record.Enemy + 1);
        else
            Badge(badge, record.Multiplayer ? ButtonIcon.Players : ButtonIcon.Notebook);
        var tag = R(area.x + 76, area.y + 5, 62, 29);
        Plate(tag, color, 6);
        Text(tag, number, 18, ink, true, true);
        Text(R(area.x + 139, area.y + 4, 87, 26), Outcome(record.Outcome), 17, OutcomeColor(record.Outcome),
             true, true);
        var name = R(area.x + 76, area.y + 35, area.width - 86, 46);
        if (self)
            Text(name, L.T("lobby.you"), 23, white, false, true);
        else
            HistoryOpponentName(name, record);
    }

    private void HistoryOpponentName(Rect area, Record record)
    {
        const string separator = " / ";
        string opponent = record.DisplayName;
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

    private static string HistoryConditions(Record first, Record second, string left, string right)
    {
        if (second == null)
            return L.T("notebook.play_one_more_battle_to");
        if (first.Multiplayer != second.Multiplayer)
            return (first.Multiplayer ? right : left) + L.T("notebook.is_the_only_local_play");
        if (first.Multiplayer)
            return L.T("notebook.both_are_local_play_your");
        if (first.Version != second.Version || first.Rules != second.Rules)
            return L.T("notebook.these_logs_use_different_game");
        return first.Version == ProfileVersion ? L.T("notebook.previous_rules") : L.T("notebook.older_log");
    }

    private static string HistoryMetric(Record record, int metric)
    {
        if (record == null)
            return "";
        if (metric == 1)
            return GameCopy.MetricValue(metric, record.PlayerHp);
        if (metric == 2)
            return GameCopy.MetricValue(metric, record.Time);
        return record.HasSample(metric) ? GameCopy.MetricValue(metric, record.Metrics[metric]) : "―";
    }

    private void HistoryBar(Rect area, float value, float max, Color color, string unit = "")
    {
        Text(R(area.x, area.y, 84, area.height), value.ToString(unit.Length == 0 ? "0.#" : "0.0") + unit, 18,
             white, false, true);
        Gauge(R(area.x + 92, area.center.y - 4, area.width - 92, 8), value, max, color, ink);
    }
    internal static void RefreshHistory()
    {
        LegacyNames = new string[] { L.T("notebook.charge_time"),   L.T("notebook.shot_count"),
                                     L.T("notebook.charge_cancel"), L.T("notebook.guard_at"),
                                     L.T("notebook.dodge_at"),      L.T("notebook.guard_time"),
                                     L.T("notebook.start_healing"), L.T("notebook.stop_healing"),
                                     L.T("notebook.start_refill"),  L.T("notebook.refill_to") };
    }
}
}
