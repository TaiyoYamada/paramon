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
        float listHeight = sets.Count == 0 || pageCount > 1 ? 698 : 89 + sets.Count * 67;
        Panel(R(28, 124, 415, listHeight));
        Panel(R(460, 124, 712, 176));
        Panel(R(460, 316, 712, 506));
        Text(R(48, 140, 251, 49), "［保存{ほぞん}］した［設定{せってい}］", 26, white, false, true);
        Plate(R(312, 149, 110, 35), ink, 13);
        Text(R(312, 146, 110, 41), $"{sets.Count} / {PresetLimit}", 22, gold, true, true);

        if (sets.Count == 0)
        {
            Badge(R(107, 288, 257, 249), HomeIcon.Settings);
            Text(R(54, 542, 363, 97), "まだ［保存{ほぞん}］した\n［設定{せってい}］がないよ", 25, muted, true,
                 true);
        }

        for (int index = presetOffset; index < Mathf.Min(sets.Count, presetOffset + PresetsPerPage); index++)
        {
            float y = 200 + (index - presetOffset) * 67;
            Rect card = R(46, y, 378, 61);
            bool active = presetIndex == index;
            Color foreground = active ? ink : white;
            Tile(card, active);
            Text(R(53, y, 29, 61), active ? "●" : $"{index + 1}", 17, active ? ink : muted, true, true);
            Text(R(87, y, 225, 61), sets[index].Name, 23, foreground, false, true);
            for (int i = 0; i < BattleSettings.ParameterCount; i++)
            {
                float height = 4 + 3 * sets[index].Settings.GetStep(i);
                Plate(R(319 + i * 9, y + 46 - height, 6, height), active ? ink : aqua, 2);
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
            if (Button(R(46, 750, 108, 55), "〈", null, 24, !confirming && presetOffset > 0))
                presetOffset -= PresetsPerPage;
            if (Button(R(316, 750, 108, 55), "〉", null, 24,
                       !confirming && presetOffset + PresetsPerPage < sets.Count))
                presetOffset += PresetsPerPage;
            Text(R(165, 750, 140, 55), $"{presetOffset / PresetsPerPage + 1} / {pageCount}", 22, muted, true);
        }

        Text(R(482, 139, 377, 50), "［今{いま}］の［設定{せってい}］を［保存{ほぞん}］", 27, white, false,
             true);
        Text(R(485, 191, 420, 36), "［名前{なまえ}］（かな・［英数字{えいすうじ}］）", 19, muted);
        Rect nameArea = R(482, 228, 433, 54);
        if (confirming)
        {
            Plate(nameArea, ink, 13);
            Text(R(498, 228, 401, 54), presetName, 20, muted);
        }
        else
        {
            presetName = NameField(nameArea, "presetName", presetName);
        }
        string name = presetName.Trim();
        if (Button(R(930, 228, 220, 55), "［新{あたら}］しく［保存{ほぞん}］", orange, 23,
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
            Plate(R(931, 149, 217, 48), Color.Lerp(ink, aqua, flash * .18f), 14);
            Text(R(931, 149, 217, 48), "［保存{ほぞん}］したよ", 23, aqua, true, true);
        }
        else if (sets.Count >= PresetLimit)
        {
            Text(R(931, 148, 217, 50), "20［件{けん}］でいっぱい", 19, gold, true, true);
        }

        var chosen = presetIndex >= 0 ? sets[presetIndex] : null;
        if (confirming)
        {
            bool delete = pendingPresetAction == PresetAction.Delete;
            Color accent = delete ? coral : gold;
            Plate(R(478, 334, 676, 365), ink, 18);
            Text(R(502, 351, 628, 70),
                 delete ? "この［設定{せってい}］を［消{け}］す？"
                        : "この［設定{せってい}］を［上書{うわが}］きする？",
                 32, accent, true, true);
            Text(R(503, 428, 626, 49), chosen.Name, 34, white, true, true);
            if (!delete && name != chosen.Name)
                Text(R(503, 479, 626, 51), "［新{あたら}］しい［名前{なまえ}］  " + name, 25, white, true,
                     true);
            Text(
                R(503, 535, 626, 65),
                delete
                    ? "［消{け}］した［設定{せってい}］は［戻{もど}］せないよ。"
                    : "［保存{ほぞん}］した［値{あたい}］を、［今{いま}］の［値{あたい}］に［入{い}］れ［替{か}］えるよ。",
                22, muted, true);
            if (Button(R(498, 616, 307, 65), "やめる", null, 25))
                pendingPresetAction = PresetAction.None;
            if (Button(R(826, 616, 308, 65), delete ? "［消{け}］す" : "［上書{うわが}］きする", accent, 25))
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

        Text(R(483, 326, 446, 49), chosen?.Name ?? "［今{いま}］の［設定{せってい}］", 30, white, false,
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
            Text(R(x + 13, y + 1, 304, 29), settingCopy.Name, 18, white, false, true);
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
                    ? "［名前{なまえ}］をつけて、この10［個{こ}］の［値{あたい}］を［保存{ほぞん}］しよう"
                    : "［左{ひだり}］から［設定{せってい}］を［選{えら}］ぶと、［今{いま}］と［比{くら}］べられるよ",
                23, muted, true);
            return;
        }

        Plate(R(934, 339, 214, 40), ink, 12);
        Text(R(934, 337, 214, 43),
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
