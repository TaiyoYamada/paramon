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
    private (BattleResult Result, Record Latest, int[] Outfit, bool Network, bool Second,
             bool Saved)? historyReplay;
    private Record mismatchedReplay;
    private bool generationsFromHistory;

    private bool ReturnFromHistoryGenerations()
    {
        if (!generationsFromHistory)
            return false;
        generationsFromHistory = false;
        comparing = false;
        Page origin = returnFromHistory;
        Go(Page.History);
        returnFromHistory = origin;
        return true;
    }

    private void OpenHistoryReplay(Record record)
    {
        var match = Recreate(record);
        if (match == null)
        {
            mismatchedReplay = record;
            return;
        }
        historyReplay = (result, latest, recordedPeerOutfit, networkBattle, localSecond, saved);
        result = match;
        latest = record;
        recordedPeerOutfit = record.HasOpponentSettings ? player.Outfit : null;
        networkBattle = localSecond = false;
        saved = true;
        Go(Page.Replay);
    }

    private bool ReturnFromHistoryReplay()
    {
        if (historyReplay == null)
            return false;
        (result, latest, recordedPeerOutfit, networkBattle, localSecond, saved) = historyReplay.Value;
        historyReplay = null;
        Page origin = returnFromHistory;
        Go(Page.History);
        returnFromHistory = origin;
        return true;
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
            generationsFromHistory = true;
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
            HistoryOpponentName(R(100, y + 37, 119, 52), record);
            if (Button(R(286, y + 39, 57, 51), "A", selectedA ? orange : null, 24))
            {
                if (secondRecord == index)
                {
                    secondRecord = firstRecord;
                    pickedB = Time.unscaledTime;
                }
                firstRecord = index;
                pickedA = Time.unscaledTime;
            }
            if (Button(R(224, y + 39, 57, 51), "B", selectedB ? aqua : null, 24, records.Count > 1))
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
        bool generationFight = first.HasOpponentSettings || second?.HasOpponentSettings == true;
        int load = -1;
        if (canChangeSettings)
        {
            if (Button(R(878, 30, 293, 68),
                       L.T("notebook.tune_with_a") + "  #" + (records.Count - firstRecord), orange, 22,
                       first.Version == ProfileVersion))
                load = firstRecord;
            if (Button(R(569, 30, 293, 68),
                       L.T("notebook.tune_with_b") +
                           (second == null ? "" : "  #" + (records.Count - secondRecord)),
                       aqua, 22, second?.Version == ProfileVersion))
                load = secondRecord;
        }
        Text(R(409, 140, 239, 39), L.T("match.battle_results"), 25, white, false, true);
        bool hasConditions = CurrentEnemy(first) && CurrentEnemy(second);
        if (hasConditions && !learned)
        {
            bool sameOpponent = first.Enemy == second.Enemy;
            string opponent = sameOpponent ? L.T("match.same") : L.T("match.different");
            string seed = first.Seed == second.Seed ? L.T("match.same") : L.T("match.different");
            var key = R(403, 177, 249, 52);
            if (Press(key))
                Go(Page.Conditions);
            Rect face = Key(key, slate, Down(key));
            Text(R(face.x, face.y, 108, face.height), L.T("match.opp") + opponent, 17, white, true, true);
            Text(R(face.x + 108, face.y, 119, face.height), L.T("match.seed_prefix") + seed, 17, white, true,
                 true);
            NavigationIcon(R(face.xMax - 19, face.center.y - 10, 20, 20), 4);
        }
        else if ((generationFight || learned) && CanRecreate(first) && CanRecreate(second))
        {
            if (Button(R(403, 177, 249, 52), L.T("timeline.open"), slate, 17))
            {
                OpenTimeline(-1);
                return;
            }
        }
        else if (!generationFight)
            Text(R(409, 177, 244, 51), HistoryConditions(first, second), 17, muted);
        // 変更の前後を見失わないように、結果の列も下のカードと同じ B → A に並べる。
        float columnA = second == null ? 660 : 909;
        const float columnB = 660;
        HistoryFighter(R(columnA, 140, 236, 83), first, records.Count - firstRecord, "A", orange);
        if (second != null)
            HistoryFighter(R(columnB, 140, 236, 83), second, records.Count - secondRecord, "B", aqua);

        if (Button(R(386, 30, 169, 68),
                   largeSettings ? L.T("notebook.back_to_chart") : L.T("notebook.expand_settings"),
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
        if (learned || generationFight)
        {
            var area = R(401, heading, 756, 661 - heading);
            if (learned)
            {
                if (first.Settings?.HasBrain == true)
                    PersonalityTable(
                        area, Dqn.Personality(first.Settings.Weights),
                        second?.Settings?.HasBrain == true ? Dqn.Personality(second.Settings.Weights) : null,
                        "A", "B");
                else
                    PersonalityTable(area, Dqn.Personality(second.Settings.Weights), null, "B", "");
            }
            if (CanRecreate(first) && Button(R(900, 682, 238, 61), "A  " + L.T("match.replay"), orange, 23))
            {
                OpenHistoryReplay(first);
                return;
            }
            if (CanRecreate(second) && Button(R(641, 682, 238, 61), "B  " + L.T("match.replay"), aqua, 23))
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
                PolicyTable(area, first.Settings, null, "A", "");
            else
                PolicyTable(area, second.Settings, first.Settings, "B", "A", reversed: true);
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
        bool aNext = comparable && !aBatch && !bBatch && secondRecord == firstRecord + 1;
        bool bNext = comparable && !aBatch && !bBatch && firstRecord == secondRecord + 1;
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
                    single && hasConditions && first.Enemy == second.Enemy && first.Seed == second.Seed;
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
                    Text(R(426, card.yMax + 5, 707, 46), "B → A    " + hpChange + "     " + timeChange, 21,
                         white, true, true);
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
        string headingA = aNext ? L.T("notebook.a_after") : bNext ? L.T("notebook.a_before") : "A";
        string headingB = aNext ? L.T("match.b_before") : bNext ? L.T("notebook.b_after") : "B";
        if (showCards)
        {
            Text(R(725, heading, 143, 45), headingB + "  #" + (records.Count - secondRecord), 20, aqua, true,
                 true);
            Text(R(873, heading, 61, 45), "→", 24, white, true, true);
            Text(R(937, heading, 179, 45), headingA + "  #" + (records.Count - firstRecord), 20, orange, true,
                 true);
        }
        else if (!showNoChanges)
            Text(R(second == null ? 714 : 821, heading, 93, 45), headingA, 20, orange, true, true);
        if (comparable && !showCards && !showNoChanges)
        {
            Text(R(714, heading, 93, 45), headingB, 20, aqua, true, true);
            Text(R(943, heading, 205, 45), L.T("notebook.change_from_b_to_a"), 18, white, false, true);
        }
        if (showNoChanges)
        {
            float top = (heading + 46 + 763 - 156) / 2;
            Plate(R(491, top, 575, 156), slate, 16, graphite);
            Text(R(509, top + 21, 539, 56), L.T("notebook.same_settings_in_both_logs"), 28, white, true,
                 true);
            string conditions = hasConditions ? L.T("notebook.opponent_seed") : L.T("batch.opponent");
            string prompt = largeSettings
                                ? conditions + L.T("notebook.see_the_chart_to_compare")
                                : L.T("notebook.check") + conditions + L.T("notebook.and_compare_results");
            Text(R(509, top + 85, 539, 45), prompt, 20, muted, true);
        }

        string note;
        if (mixed)
            note = L.T("notebook.these_logs_use_different_sets");
        else if (changed > 1 && CurrentEnemy(first) && CurrentEnemy(second) && first.Enemy == second.Enemy &&
                 first.Seed == second.Seed)
            note = L.T("notebook.isolate_change");
        else if (aBatch && bBatch)
            note = first.Batch == second.Batch ? L.T("notebook.a_and_b_are_from")
                                               : L.T("notebook.different_batches");
        else if (aBatch || bBatch)
            note = (aBatch ? "A" : "B") + L.T("notebook.is_the_only_log_from");
        else if (aNext || bNext)
            note = (aNext ? L.T("notebook.a_comes_right_after_b") : L.T("notebook.b_comes_right_after_a")) +
                   L.T("notebook.period");
        else
            note = L.T("notebook.there_are_other_logs_between");
        if (second != null || (!largeSettings && historyMetric == 5))
            Text(R(409, 775, 741, 34), !largeSettings && historyMetric == 5 ? GameCopy.DodgeRateHelp : note,
                 18, muted);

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
        float markerWidth = 25 * scale;
        Rect markerB = R(badgeB.x + 5, badgeB.y + 6 * scale, markerWidth, 28 * scale);
        Rect markerA = R(badgeA.x + 5, markerB.y, markerWidth, markerB.height);
        Plate(markerB, aqua, 5);
        Plate(markerA, orange, 5);
        int markerSize = Mathf.RoundToInt(17 * scale);
        Text(markerB, "B", markerSize, ink, true, true);
        Text(markerA, "A", markerSize, ink, true, true);
        int valueSize = Mathf.RoundToInt(24 * scale);
        Text(R(markerB.xMax + 2, badgeB.y, badgeB.xMax - markerB.xMax - 5, badgeHeight), valueB, valueSize,
             aqua, true, true);
        Text(R(markerA.xMax + 2, badgeA.y, badgeA.xMax - markerA.xMax - 5, badgeHeight), valueA, valueSize,
             orange, true, true);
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

    private void HistoryFighter(Rect area, Record record, int number, string marker, Color color,
                                bool self = false)
    {
        Plate(area, ink, 12);
        Rect badge = R(area.x + 8, area.y + 6, 57, 70);
        Plate(badge, new Color(color.r, color.g, color.b, .14f), 8);
        bool hasPortrait = self || CurrentEnemy(record);
        var face = R(badge.x - 1, badge.y - 2, 59, 55);
        if (self)
            Head(face, null);
        else if (hasPortrait)
            Portrait(face, record.Enemy + 1);
        Rect tab = hasPortrait ? R(badge.x, badge.y + 50, badge.width, 20) : badge;
        Plate(tab, color, 7);
        Text(tab, marker, hasPortrait ? 16 : 30, ink, true, true);
        Text(R(area.x + 76, area.y + 4, 55, 26), "#" + number, 18, color, false, true);
        Text(R(area.x + 139, area.y + 4, 87, 26), Outcome(record.Outcome), 17, OutcomeColor(record.Outcome),
             true, true);
        var name = R(area.x + 76, area.y + 30, area.width - 86, 51);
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

    private static string HistoryConditions(Record first, Record second)
    {
        if (second == null)
            return L.T("notebook.play_one_more_battle_to");
        if (first.Multiplayer != second.Multiplayer)
            return (first.Multiplayer ? "A" : "B") + L.T("notebook.is_the_only_local_play");
        if (first.Multiplayer)
            return L.T("notebook.both_are_local_play_your");
        if (first.Version != second.Version || first.Rules != second.Rules)
            return L.T("notebook.these_logs_use_different_game");
        return first.Version == ProfileVersion ? L.T("notebook.previous_rules")
                                               : L.T("notebook.older_log_seed_unknown");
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
