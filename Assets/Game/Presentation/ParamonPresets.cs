using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private enum PresetAction
    {
        None,
        Overwrite,
        Delete
    }

    private const int PresetLimit = 20;
    private const int PresetsPerPage = 8;
    private PresetAction pendingPresetAction;
    private float presetSavedAt = -10;

    private void Presets()
    {
        var sets = player.Presets;
        bool confirming = pendingPresetAction != PresetAction.None;
        int pageCount = Mathf.Max(1, (sets.Count + PresetsPerPage - 1) / PresetsPerPage);
        int visibleCount = Mathf.Min(sets.Count - presetOffset, PresetsPerPage);
        bool showBarNumbers = visibleCount > 4;
        float firstRow = pageCount > 1 ? 278 : 221;
        if (showBarNumbers && !sets.Exists(item => item.Settings.Trained))
            firstRow += 16;
        float listHeight = sets.Count == 0 ? 698 : firstRow - 124 + visibleCount * 63 + 24;
        Panel(R(28, 124, 415, listHeight));
        Panel(R(460, 124, 712, 184));
        Panel(R(460, 326, 712, 496));
        WorkshopIcon(R(48, 137, 68, 68), 2);
        Text(R(126, 145, 174, 52), L.T("presets.presets"), 24, white, false, true);
        Text(R(310, 133, 111, 29), L.F("presets.up_to_presets", PresetLimit), 15, muted, true, true);
        Plate(R(310, 164, 111, 38), white, 9);
        Text(R(310, 162, 111, 42), $"{sets.Count} / {PresetLimit}", 23, ink, true, true);

        if (sets.Count == 0)
        {
            WorkshopIcon(R(104, 295, 263, 263), 2);
            Text(R(52, 554, 367, 58), L.T("presets.no_presets_yet"), 26, white, true, true);
            Text(R(52, 617, 367, 76), L.T("presets.tried_a_setup_you_like"), 21, muted, true);
        }

        if (showBarNumbers && !sets.Exists(item => item.Settings.Trained))
        {
            for (int i = 0; i < BattleSettings.ParameterCount; i++)
                Text(R(101 + i * 31, firstRow - 20, 25, 18), $"{i + 1}", 14, muted, true, true);
        }

        for (int index = presetOffset; index < presetOffset + visibleCount; index++)
        {
            float y = firstRow + (index - presetOffset) * 63;
            Rect card = R(46, y, 378, 57);
            bool active = presetIndex == index;
            Color foreground = active ? ink : white;
            y += Tile(card, active);
            Plate(R(56, y + 12, 32, 32), ink, 8);
            Text(R(56, y + 12, 32, 32), $"{index + 1}", 17, active ? gold : white, true, true);
            Text(R(101, y + 2, 292, 28), sets[index].Name, 20, foreground, false, true);
            if (active)
                Plate(R(401, y + 12, 9, 9), ink);
            if (sets[index].Settings.Trained)
                Text(R(101, y + 29, 296, 23), L.T("rl.ready"), 15, active ? ink : aqua, false, true);
            else
                for (int i = 0; i < BattleSettings.ParameterCount; i++)
                {
                    float x = 101 + i * 31;
                    float height = 3 + 1.5f * sets[index].Settings.GetStep(i);
                    Plate(R(x, y + 32, 25, 16.5f), active ? gold : ink, 3);
                    Plate(R(x, y + 48.5f - height, 25, height), active ? ink : aqua, 3);
                }
            if (!confirming && Press(card))
            {
                GUIUtility.keyboardControl = 0;
                presetIndex = index;
                presetName = sets[index].Name;
                presetSavedAt = -10;
            }
        }
        if (pageCount > 1)
        {
            if (Button(R(46, 214, 84, 51), "", enabled: !confirming && presetOffset > 0,
                       symbol: ButtonIcon.PreviousPage))
                presetOffset -= PresetsPerPage;
            if (Button(R(340, 214, 84, 51), "",
                       enabled: !confirming && presetOffset + PresetsPerPage < sets.Count,
                       symbol: ButtonIcon.NextPage))
                presetOffset += PresetsPerPage;
            Text(R(138, 211, 194, 50), L.F("presets.page", presetOffset / PresetsPerPage + 1, pageCount), 20,
                 muted, true, true);
        }

        Text(R(482, 137, 411, 50), L.T("presets.save_current_setup"), 27, white, false, true);
        Text(R(485, 192, 420, 35), L.T("presets.name_kana_letters_or_numbers"), 18, muted, false, true);
        Rect nameArea = R(482, 232, 433, 54);
        if (confirming)
            NameField(nameArea, "presetName", presetName, readOnly: true);
        else
            presetName = NameField(nameArea, "presetName", presetName);
        string name = presetName.Trim();
        if (Button(R(930, 232, 220, 55), L.T("presets.save_new_preset"), orange, 23,
                   !confirming && name.Length > 0 && sets.Count < PresetLimit))
        {
            GUIUtility.keyboardControl = 0;
            sets.Add(new Preset { Name = name, Settings = player.Settings.Clone(), Report = player.Report });
            presetIndex = sets.Count - 1;
            presetOffset = presetIndex / PresetsPerPage * PresetsPerPage;
            presetName = name;
            presetSavedAt = Time.unscaledTime;
            PersistPlayer();
            return;
        }

        float sinceSave = Time.unscaledTime - presetSavedAt;
        if (sinceSave < 2.8f)
        {
            float flash = Mathf.Clamp01(1 - sinceSave * 2);
            Plate(R(931, 145, 217, 43), Color.Lerp(ink, aqua, flash * .18f), 11);
            Text(R(931, 145, 217, 43), L.T("presets.saved"), 23, aqua, true, true);
        }
        else if (sets.Count >= PresetLimit)
        {
            Text(R(931, 144, 217, 46), L.F("presets.all_slots_full", PresetLimit), 19, gold, true, true);
        }
        else if (!confirming)
        {
            Text(R(931, 194, 217, 30), L.T("presets.save_as_new_preset"), 16, muted, true);
        }

        var chosen = presetIndex >= 0 ? sets[presetIndex] : null;
        if (visibleCount > 0 && visibleCount <= 4)
        {
            float y = 142 + listHeight;
            Panel(R(28, y, 415, 258));
            WorkshopIcon(R(48, y + 15, 65, 65), 2);
            Text(R(124, y + 14, 295, 31),
                 chosen == null ? L.T("presets.current_setup") : L.T("presets.selected_preset"), 19, muted,
                 false, true);
            if (chosen != null)
                Text(R(124, y + 47, 295, 31), chosen.Name, 23, white, false, true);
            else
                Text(R(124, y + 47, 295, 31), L.T("presets.pick_a_preset_above"), 20, white, false, true);

            var guideSettings = chosen?.Settings ?? player.Settings;
            Plate(R(48, y + 88, 375, 83), ink, 10);
            if (guideSettings.Trained || player.Settings.Trained)
            {
                Text(R(62, y + 91, 346, 38), L.T("rl.policy"), 22, gold, true, true);
                Text(R(62, y + 130, 346, 36), guideSettings.Trained ? L.T("rl.ready") : L.T("rl.initial"), 19,
                     white, true, true);
                Text(R(62, y + 174, 346, 33), L.T("rl.basic") + " / " + L.T("rl.burst"), 18, aqua, true,
                     true);
                Text(R(62, y + 207, 346, 33), L.T("rl.evade") + " / " + L.T("rl.guard"), 18, aqua, true,
                     true);
            }
            else
            {
                for (int index = 0; index < BattleSettings.ParameterCount; index++)
                {
                    float x = 72 + index * 33;
                    float height = 4 + 4 * guideSettings.GetStep(index);
                    Plate(R(x, y + 98, 24, 40), slate, 4);
                    Plate(R(x, y + 138 - height, 24, height), gold, 4);
                    Text(R(x, y + 141, 24, 22), $"{index + 1}", 15, white, true, true);
                }
                Text(R(48, y + 175, 375, 29), L.T("presets.taller_bars_mean_higher_values"), 18, white, true);
                if (!confirming)
                    Text(R(48, y + 204, 375, 29), L.T("presets.numbers_match_the_list_on"), 18, white, true);
            }
        }

        if (confirming)
        {
            bool delete = pendingPresetAction == PresetAction.Delete;
            Color accent = delete ? coral : gold;
            if (delete)
            {
                WorkshopIcon(R(755, 337, 122, 122), 2);
                Text(R(502, 463, 628, 55), L.T("presets.delete_this_preset"), 32, accent, true, true);
            }
            else
            {
                WorkshopIcon(R(494, 343, 72, 72), 2);
                Text(R(581, 343, 551, 72), L.T("presets.replace_this_preset"), 32, accent, false, true);
            }

            float nameY = delete ? 520 : 423;
            Plate(R(482, nameY, 668, 96), ink, 13);
            bool renaming = !delete && name != chosen.Name;
            float originalNameY = nameY + (renaming ? 6 : 28);
            Text(R(502, originalNameY, 155, 40), L.T("presets.saved_name"), 18, muted, false, true);
            Text(R(664, originalNameY, 466, 40), chosen.Name, 25, delete ? white : gold, false, true);
            if (renaming)
            {
                Text(R(502, nameY + 50, 155, 40), L.T("presets.new_name"), 18, muted, false, true);
                Text(R(664, nameY + 50, 466, 40), name, 25, gold, false, true);
            }

            if (delete)
                Text(R(503, 623, 626, 45), L.T("presets.this_preset_will_be_gone"), 22, muted, true);
            else if (Event.current.type == EventType.Repaint)
            {
                var (count, settingName, before, after) =
                    GameCopy.FirstChange(chosen.Settings, player.Settings);
                Plate(R(482, 532, 668, 132), ink, 13);
                if (count == 0)
                    Text(R(502, 532, 628, 132), L.T("presets.values_stay_the_same"), 23, gold, true, true);
                else
                {
                    Text(R(502, 538, 628, 38), L.T("presets.saved_values_to_current_values"), 21, gold, true,
                         true);
                    Text(R(502, 578, 376, 49), settingName, 22, white, false, true);
                    Text(R(892, 578, 238, 49), $"{before} → {after}", 23, gold, true, true);
                    if (count > 1)
                        Text(R(502, 626, 628, 32), L.F("presets.more_values", count - 1), 17, muted, true);
                }
            }

            // 通常の読み込み・上書き・削除ボタンと重ねず、連打による確定を防ぐ。
            if (Button(R(482, 680, 323, 55), L.T("presets.cancel"), null, 25))
                pendingPresetAction = PresetAction.None;
            if (Button(R(826, 680, 324, 55), delete ? L.T("presets.delete") : L.T("presets.replace"), accent,
                       25))
            {
                if (delete)
                {
                    sets.RemoveAt(presetIndex);
                    presetIndex = -1;
                    presetName = "";
                    presetSavedAt = -10;
                    presetOffset = Mathf.Min(
                        presetOffset, Mathf.Max(0, (sets.Count - 1) / PresetsPerPage * PresetsPerPage));
                }
                else
                {
                    sets[presetIndex] = new Preset { Name = name, Settings = player.Settings.Clone(),
                                                     Report = player.Report };
                    presetName = name;
                    presetSavedAt = Time.unscaledTime;
                }
                pendingPresetAction = PresetAction.None;
                PersistPlayer();
            }
            return;
        }

        Text(R(483, 338, 446, 43), chosen?.Name ?? L.T("presets.current_setup"), 28, white, false, true);
        var shown = chosen?.Settings ?? player.Settings;
        int changes = GameCopy.FirstChange(player.Settings, shown).Count;
        if (shown.HasBrain || shown.Trained || player.Settings.HasBrain || player.Settings.Trained)
            PolicyTable(R(482, 409, 668, 313), shown, chosen == null ? null : player.Settings,
                        L.T("rl.policy"), L.T("presets.current_setup"));
        else
        {
            for (int index = 0; index < BattleSettings.ParameterCount; index++)
            {
                float x = 482 + index % 2 * 338;
                float y = 409 + index / 2 * 64;
                var settingCopy = GameCopy.Settings[index];
                float beforeValue = player.Settings.GetValue(index);
                float afterValue = shown.GetValue(index);
                bool changed = !Mathf.Approximately(beforeValue, afterValue);

                Plate(R(x, y, 330, 58), ink, 11);
                if (changed)
                    Plate(R(x + 2, y + 11, 4, 36), gold, 2);
                Color valueColor = changed ? gold : aqua;
                Plate(R(x + 13, y + 6, 25, 23), changed ? gold : slate, 5);
                Text(R(x + 13, y + 6, 25, 23), $"{index + 1}", 14, changed ? ink : white, true, true);
                Text(R(x + 46, y + 1, 271, 29), settingCopy.Name, 18, white, false, true);
                Plate(R(x + 13, y + 44, 89, 5), slate, 2);
                int step = shown.GetStep(index);
                Plate(R(x + 13, y + 44, 8 + step * 9, 5), valueColor, 2);
                Plate(R(x + 14 + step * 9, y + 41, 5, 11), valueColor, 2);

                string value = settingCopy.Format(afterValue);
                if (changed)
                    value = $"{settingCopy.Format(beforeValue)} → {value}";
                Text(R(x + 114, y + 31, 203, 27), value, 17, valueColor, true, true);
            }
        }
        if (chosen == null)
        {
            Text(R(483, 737, 665, 63),
                 sets.Count == 0 ? L.T("presets.save_all_settings_in_one")
                                 : L.T("presets.pick_a_preset_on_the"),
                 23, muted, true);
            return;
        }

        Plate(R(934, 340, 214, 38), ink, 12);
        Text(R(934, 338, 214, 42),
             changes == 0 ? L.T("presets.same_as_current_setup")
                          : L.F("presets.settings_will_change", changes),
             21, changes == 0 ? muted : gold, true, true);
        Text(R(485, 374, 663, 33),
             changes == 0 ? L.T("presets.saved_values") : L.T("presets.loading_changes_your_values_to"), 18,
             muted);
        if (Button(R(482, 743, 252, 61), L.T("presets.load"), aqua, 24))
        {
            LoadSettings(chosen.Settings, report: chosen.Report);
            return;
        }
        if (Button(R(746, 743, 230, 61), L.T("presets.replace_with_current_setup"), null, 20,
                   name.Length > 0))
        {
            GUIUtility.keyboardControl = 0;
            pendingPresetAction = PresetAction.Overwrite;
        }
        if (Button(R(988, 743, 162, 61), L.T("presets.delete"), null, 22))
        {
            GUIUtility.keyboardControl = 0;
            pendingPresetAction = PresetAction.Delete;
        }
    }
}
}
