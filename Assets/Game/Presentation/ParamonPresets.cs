using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const int PresetLimit = 20;

    private void Presets()
    {
        var sets = player.Presets;
        Panel(R(30, 126, 495, 698));
        Panel(R(545, 126, 623, 698));
        Text(R(52, 143, 453, 55),
             "［保存{ほぞん}］した［設定{せってい}］  " + sets.Count + " / " + PresetLimit, 25, white, false,
             true);

        if (sets.Count == 0)
            Text(R(51, 211, 452, 68), "まだ［保存{ほぞん}］した［設定{せってい}］がないよ。", 24, muted);
        for (int index = presetOffset; index < Mathf.Min(sets.Count, presetOffset + 8); index++)
        {
            if (Button(R(50, 213 + (index - presetOffset) * 64, 453, 55), sets[index].Name,
                       presetIndex == index ? orange : null, 24))
            {
                presetIndex = index;
                presetName = sets[index].Name;
                confirmDelete = false;
            }
        }
        if (Button(R(50, 754, 209, 50), "〈", null, 24, presetOffset > 0))
            presetOffset -= 8;
        if (Button(R(293, 754, 209, 50), "〉", null, 24, presetOffset + 8 < sets.Count))
            presetOffset += 8;

        Text(R(569, 149, 571, 60), "［設定{せってい}］の［名前{なまえ}］（かな・ローマ［字{じ}］）", 27,
             white, false, true);
        var field = new GUIStyle(GUI.skin.textField) { font = RubyText.Font, fontSize = 27,
                                                       alignment = TextAnchor.MiddleLeft,
                                                       padding = new RectOffset(15, 15, 0, 0) };
        presetName = RubyText.ExternalName(GUI.TextField(R(569, 224, 571, 57), presetName, 20, field), true);
        string name = presetName.Trim();
        bool selected = presetIndex >= 0;
        if (sets.Count >= PresetLimit)
            Text(R(569, 290, 571, 39), "20［個{こ}］まで［保存{ほぞん}］できるよ。", 22, muted);
        if (Button(R(569, 341, 571, 65),
                   "［今{いま}］の［設定{せってい}］を［新{あたら}］しく［保存{ほぞん}］", orange, 26,
                   name.Length > 0 && sets.Count < PresetLimit))
        {
            sets.Add(new Preset { Name = name, Settings = player.Settings.Clone() });
            presetIndex = sets.Count - 1;
            presetOffset = presetIndex / 8 * 8;
            confirmDelete = false;
            PersistPlayer();
        }
        if (Button(R(569, 426, 571, 65), "［選{えら}］んだ［設定{せってい}］を［読{よ}］み［込{こ}］む", null,
                   26, selected))
        {
            player.Settings = sets[presetIndex].Settings.Clone();
            PersistPlayer();
            Go(Page.Settings);
        }
        if (Button(R(569, 511, 571, 65), "［選{えら}］んだところに［上書{うわが}］き", null, 26,
                   selected && name.Length > 0))
        {
            sets[presetIndex] = new Preset { Name = name, Settings = player.Settings.Clone() };
            confirmDelete = false;
            PersistPlayer();
        }
        if (confirmDelete)
        {
            Text(R(569, 607, 571, 52), sets[presetIndex].Name + " を［消{け}］す？", 26);
            if (Button(R(569, 676, 277, 59), "やめる", null, 25))
                confirmDelete = false;
            if (Button(R(863, 676, 277, 59), "［消{け}］す", gold, 25))
            {
                sets.RemoveAt(presetIndex);
                presetIndex = -1;
                presetName = "";
                presetOffset = Mathf.Min(presetOffset, Mathf.Max(0, (sets.Count - 1) / 8 * 8));
                confirmDelete = false;
                PersistPlayer();
            }
        }
        else if (Button(R(569, 611, 571, 65), "［選{えら}］んだ［設定{せってい}］を［消{け}］す", null, 26,
                        selected))
            confirmDelete = true;
    }
}
}
