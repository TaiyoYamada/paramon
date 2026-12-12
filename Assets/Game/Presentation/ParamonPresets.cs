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
    private PresetAction pendingPresetAction;
    private const int PresetLimit = 20;
    private const int PresetsPerPage = 8;

    private void Presets()
    {
        var sets = player.Presets;
        Panel(R(28, 124, 392, 698));
        Panel(R(444, 124, 728, 698));
        Text(R(48, 142, 220, 46), "［保存{ほぞん}］した［設定{せってい}］", 25, white, false, true);
        Plate(R(278, 150, 118, 35), ink, 13);
        Text(R(282, 146, 110, 43), $"{sets.Count} / {PresetLimit}", 22, gold, true, true);

        if (sets.Count == 0)
            Text(R(48, 211, 348, 68), "まだ［設定{せってい}］を［保存{ほぞん}］していないよ。", 23, muted);
        for (int index = presetOffset; index < Mathf.Min(sets.Count, presetOffset + PresetsPerPage); index++)
        {
            float y = 204 + (index - presetOffset) * 66;
            var card = R(46, y, 356, 57);
            bool active = presetIndex == index;
            Tile(card, active);
            Text(R(60, y, 231, 57), sets[index].Name, 23, active ? ink : white, false, true);
            for (int i = 0; i < GameCopy.Settings.Length; i++)
            {
                float h = 4 + sets[index].Settings.GetStep(i) * 3;
                Plate(R(301 + i * 9, y + 44 - h, 6, h), active ? ink : aqua, 2);
            }
            if (Press(card))
            {
                presetIndex = index;
                presetName = sets[index].Name;
                pendingPresetAction = PresetAction.None;
            }
        }
        if (Button(R(46, 751, 87, 50), "〈", null, 23, presetOffset > 0))
            presetOffset -= PresetsPerPage;
        if (Button(R(315, 751, 87, 50), "〉", null, 23, presetOffset + PresetsPerPage < sets.Count))
            presetOffset += PresetsPerPage;
        Text(
            R(143, 751, 162, 50),
            $"{presetOffset / PresetsPerPage + 1} / {Mathf.Max(1, (sets.Count + PresetsPerPage - 1) / PresetsPerPage)}",
            20, muted, true);

        Text(R(468, 145, 680, 56), "［今{いま}］の［設定{せってい}］を［保存{ほぞん}］", 30, white, false,
             true);
        Text(R(468, 210, 680, 43), "［名前{なまえ}］（かな・ローマ［字{じ}］）", 23, muted);
        presetName = NameField(R(468, 260, 680, 58), "presetName", presetName);
        string name = presetName.Trim();
        if (sets.Count >= PresetLimit)
            Text(R(468, 323, 408, 50), "20［件{けん}］まで［保存{ほぞん}］できるよ。", 20, muted);
        if (Button(R(885, 334, 263, 58), "［新{あたら}］しく［保存{ほぞん}］", orange, 23,
                   name.Length > 0 && sets.Count < PresetLimit))
        {
            sets.Add(new Preset { Name = name, Settings = player.Settings.Clone() });
            presetIndex = sets.Count - 1;
            presetOffset = presetIndex / PresetsPerPage * PresetsPerPage;
            pendingPresetAction = PresetAction.None;
            PersistPlayer();
        }

        Plate(R(462, 418, 692, 380), ink, 18);
        bool selected = presetIndex >= 0;
        if (!selected)
        {
            Text(
                R(490, 472, 634, 115),
                "［左{ひだり}］から［設定{せってい}］を［選{えら}］ぶと\nここで［読{よ}］み［込{こ}］めるよ。",
                25, muted, true);
            return;
        }

        var chosen = sets[presetIndex];
        Text(R(488, 435, 640, 59), chosen.Name, 32, white, false, true);
        int changes = 0;
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            if (chosen.Settings.GetStep(index) != player.Settings.GetStep(index))
                changes++;
        }
        Text(R(488, 500, 640, 48),
             changes == 0 ? "［今{いま}］と［同{おな}］じ［設定{せってい}］"
                          : "［今{いま}］と［違{ちが}］う［設定{せってい}］が " + changes + "［個{こ}］",
             22, changes == 0 ? muted : gold);
        if (Button(R(488, 565, 310, 59), "［読{よ}］み［込{こ}］む", aqua, 24))
        {
            LoadSettings(chosen.Settings);
            return;
        }
        if (Button(R(820, 565, 308, 59), "［今{いま}］の［設定{せってい}］で［上書{うわが}］き", null, 22,
                   name.Length > 0))
        {
            pendingPresetAction = PresetAction.Overwrite;
        }
        if (pendingPresetAction == PresetAction.None)
        {
            if (Button(R(820, 712, 308, 56), "この［設定{せってい}］を［消{け}］す", null, 21))
                pendingPresetAction = PresetAction.Delete;
            return;
        }
        bool delete = pendingPresetAction == PresetAction.Delete;
        Text(R(488, 645, 640, 56),
             chosen.Name + (delete ? " を［消{け}］す？" : " を［上書{うわが}］きする？"), 23,
             delete ? coral : gold);
        if (Button(R(488, 712, 310, 56), "やめる", null, 23))
            pendingPresetAction = PresetAction.None;
        if (Button(R(820, 712, 308, 56), delete ? "［消{け}］す" : "［上書{うわが}］きする",
                   delete ? coral : gold, 23, delete || name.Length > 0))
        {
            if (delete)
            {
                sets.RemoveAt(presetIndex);
                presetIndex = -1;
                presetName = "";
                presetOffset =
                    Mathf.Min(presetOffset, Mathf.Max(0, (sets.Count - 1) / PresetsPerPage * PresetsPerPage));
            }
            else
                sets[presetIndex] = new Preset { Name = name, Settings = player.Settings.Clone() };
            pendingPresetAction = PresetAction.None;
            PersistPlayer();
        }
    }
}
}
