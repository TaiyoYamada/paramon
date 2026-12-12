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
        if (showBarNumbers)
            firstRow += 16;
        float listHeight = sets.Count == 0 ? 698 : firstRow - 124 + visibleCount * 63 + 24;
        Panel(R(28, 124, 415, listHeight));
        Panel(R(460, 124, 712, 184));
        Panel(R(460, 326, 712, 496));
        WorkshopIcon(R(48, 137, 68, 68), 2);
        Text(R(126, 145, 174, 52), "［保存{ほぞん}］した［設定{せってい}］", 24, white, false, true);
        Text(R(310, 133, 111, 29), $"{PresetLimit}［件{{けん}}］まで", 15, muted, true, true);
        Plate(R(310, 164, 111, 38), white, 9);
        Text(R(310, 162, 111, 42), $"{sets.Count} / {PresetLimit}", 23, ink, true, true);

        if (sets.Count == 0)
        {
            WorkshopIcon(R(104, 295, 263, 263), 2);
            Text(R(52, 554, 367, 58), "ここに［設定{せってい}］がたまるよ", 26, white, true, true);
            Text(R(52, 617, 367, 76),
                 "バトルで［試{ため}］した［設定{せってい}］に\n［名前{なまえ}］をつけて［残{のこ}］そう", 21,
                 muted, true);
        }

        if (showBarNumbers)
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
            if (Button(R(46, 214, 84, 51), "〈", null, 23, !confirming && presetOffset > 0))
                presetOffset -= PresetsPerPage;
            if (Button(R(340, 214, 84, 51), "〉", null, 23,
                       !confirming && presetOffset + PresetsPerPage < sets.Count))
                presetOffset += PresetsPerPage;
            Text(R(138, 211, 194, 50), $"{presetOffset / PresetsPerPage + 1} / {pageCount} ページ", 20, muted,
                 true, true);
        }

        Text(R(482, 137, 411, 50), "［今{いま}］の［設定{せってい}］を［保存{ほぞん}］", 27, white, false,
             true);
        Text(R(485, 192, 420, 35), "［名前{なまえ}］を［入{い}］れる（かな・［英数字{えいすうじ}］）", 18,
             muted, false, true);
        Rect nameArea = R(482, 232, 433, 54);
        if (confirming)
            NameField(nameArea, "presetName", presetName, readOnly: true);
        else
            presetName = NameField(nameArea, "presetName", presetName);
        string name = presetName.Trim();
        if (Button(R(930, 232, 220, 55), "［新{あたら}］しく［保存{ほぞん}］", orange, 23,
                   !confirming && name.Length > 0 && sets.Count < PresetLimit))
        {
            GUIUtility.keyboardControl = 0;
            sets.Add(new Preset { Name = name, Settings = player.Settings.Clone() });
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
            Text(R(931, 145, 217, 43), "［保存{ほぞん}］したよ", 23, aqua, true, true);
        }
        else if (sets.Count >= PresetLimit)
        {
            Text(R(931, 144, 217, 46), $"{PresetLimit}［件{{けん}}］でいっぱい", 19, gold, true, true);
        }
        else if (!confirming)
        {
            Text(R(931, 194, 217, 30), "［別{べつ}］の［設定{せってい}］として［残{のこ}］す", 16, muted,
                 true);
        }

        var chosen = presetIndex >= 0 ? sets[presetIndex] : null;
        if (visibleCount > 0 && visibleCount <= 4)
        {
            float y = 142 + listHeight;
            Panel(R(28, y, 415, 258));
            WorkshopIcon(R(48, y + 15, 65, 65), 2);
            Text(R(124, y + 14, 295, 31),
                 chosen == null ? "［今{いま}］の［設定{せってい}］" : "［選{えら}］んだ［設定{せってい}］",
                 19, muted, false, true);
            if (chosen != null)
                Text(R(124, y + 47, 295, 31), chosen.Name, 23, white, false, true);
            else
                Text(R(124, y + 47, 295, 31), "［上{うえ}］から［設定{せってい}］を［選{えら}］ぼう", 20,
                     white, false, true);

            var guideSettings = chosen?.Settings ?? player.Settings;
            Plate(R(48, y + 88, 375, 83), ink, 10);
            for (int index = 0; index < BattleSettings.ParameterCount; index++)
            {
                float x = 72 + index * 33;
                float height = 4 + 4 * guideSettings.GetStep(index);
                Plate(R(x, y + 98, 24, 40), slate, 4);
                Plate(R(x, y + 138 - height, 24, height), gold, 4);
                Text(R(x, y + 141, 24, 22), $"{index + 1}", 15, white, true, true);
            }
            Text(R(48, y + 175, 375, 29), "［棒{ぼう}］の［高{たか}］さは［値{あたい}］の［大{おお}］きさ",
                 18, white, true);
            if (!confirming)
                Text(R(48, y + 204, 375, 29), "［番号{ばんごう}］は［右{みぎ}］とおなじ", 18, white, true);
        }

        if (confirming)
        {
            bool delete = pendingPresetAction == PresetAction.Delete;
            Color accent = delete ? coral : gold;
            WorkshopIcon(R(755, 337, 122, 122), 2);
            Text(R(502, 463, 628, 55),
                 delete ? "この［設定{せってい}］を［消{け}］す？"
                        : "この［設定{せってい}］を［上書{うわが}］きする？",
                 32, accent, true, true);
            Plate(R(482, 520, 668, 96), ink, 13);
            bool renaming = !delete && name != chosen.Name;
            float originalNameY = renaming ? 526 : 548;
            Text(R(502, originalNameY, 155, 40), "［保存{ほぞん}］した［名前{なまえ}］", 18, muted, false,
                 true);
            Text(R(664, originalNameY, 466, 40), chosen.Name, 25, white, false, true);
            if (renaming)
            {
                Text(R(502, 570, 155, 40), "［新{あたら}］しい［名前{なまえ}］", 18, muted, false, true);
                Text(R(664, 570, 466, 40), name, 25, white, false, true);
            }
            Text(
                R(503, 623, 626, 45),
                delete
                    ? "［消{け}］した［設定{せってい}］は［戻{もど}］せないよ。"
                    : "［保存{ほぞん}］した［値{あたい}］を、［今{いま}］の［値{あたい}］に［入{い}］れ［替{か}］えるよ。",
                22, muted, true);
            if (Button(R(482, 680, 323, 55), "やめる", null, 25))
                pendingPresetAction = PresetAction.None;
            if (Button(R(826, 680, 324, 55), delete ? "［消{け}］す" : "［上書{うわが}］きする", accent, 25))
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
                    sets[presetIndex] = new Preset { Name = name, Settings = player.Settings.Clone() };
                    presetName = name;
                    presetSavedAt = Time.unscaledTime;
                }
                pendingPresetAction = PresetAction.None;
                PersistPlayer();
            }
            return;
        }

        Text(R(483, 338, 446, 43), chosen?.Name ?? "［今{いま}］の［設定{せってい}］", 28, white, false,
             true);
        var shown = chosen?.Settings ?? player.Settings;
        int changes = 0;
        for (int index = 0; index < BattleSettings.ParameterCount; index++)
        {
            float x = 482 + index % 2 * 338;
            float y = 409 + index / 2 * 64;
            var settingCopy = GameCopy.Settings[index];
            float beforeValue = player.Settings.GetValue(index);
            float afterValue = shown.GetValue(index);
            bool changed = !Mathf.Approximately(beforeValue, afterValue);
            if (changed)
                changes++;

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
            {
                string before = settingCopy.Format(beforeValue);
                // 旧データに段階の途中の値がある場合も、変わる値を表示する。
                value = before == value ? beforeValue.ToString("G9") + " → " + afterValue.ToString("G9") +
                                              settingCopy.Unit
                                        : before + " → " + value;
            }
            Text(R(x + 114, y + 31, 203, 27), value, 17, valueColor, true, true);
        }

        if (chosen == null)
        {
            Text(
                R(483, 737, 665, 63),
                sets.Count == 0
                    ? "［今{いま}］の10［個{こ}］の［値{あたい}］をまとめて［保存{ほぞん}］できるよ"
                    : "［左{ひだり}］から［設定{せってい}］を［選{えら}］ぶと、［今{いま}］と［比{くら}］べられるよ",
                23, muted, true);
            return;
        }

        Plate(R(934, 340, 214, 38), ink, 12);
        Text(R(934, 338, 214, 42),
             changes == 0 ? "［今{いま}］と［同{おな}］じ" : $"{changes} / 10［個{{こ}}］が［変{{か}}］わる",
             21, changes == 0 ? muted : gold, true, true);
        Text(
            R(485, 374, 663, 33),
            changes == 0
                ? "［保存{ほぞん}］してある10［個{こ}］の［値{あたい}］"
                : "［読{よ}］み［込{こ}］むと  ［今{いま}］の［値{あたい}］ → ［保存{ほぞん}］した［値{あたい}］",
            18, muted);
        if (Button(R(482, 743, 252, 61), "［読{よ}］み［込{こ}］む", aqua, 24))
        {
            LoadSettings(chosen.Settings);
            return;
        }
        if (Button(R(746, 743, 230, 61), "［今{いま}］の［設定{せってい}］で［上書{うわが}］き", null, 20,
                   name.Length > 0))
        {
            GUIUtility.keyboardControl = 0;
            pendingPresetAction = PresetAction.Overwrite;
        }
        if (Button(R(988, 743, 162, 61), "［消{け}］す", null, 22))
        {
            GUIUtility.keyboardControl = 0;
            pendingPresetAction = PresetAction.Delete;
        }
    }
}
}
