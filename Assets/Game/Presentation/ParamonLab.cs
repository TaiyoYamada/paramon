using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private BattleSettings beforeAdjustment;
    private int lastAdjustedSetting;
    private BattleSettings dragSettings;
    private float dressDragX;
    private static readonly string[,] DressDetails = {
        { "", "つばのある［帽子{ぼうし}］", "［耳{みみ}］を［覆{おお}］う" },
        { "", "［青{あお}］いレンズ", "［口{くち}］を［覆{おお}］う" },
        { "", "ファスナーつき", "［胸{むね}］を［守{まも}］るプレート" },
        { "", "［短{みじか}］いズボン", "［横{よこ}］にポケット" },
        { "", "［白{しろ}］いひも［靴{ぐつ}］", "［足首{あしくび}］を［覆{おお}］う" },
        { "", "ポケットつき", "2［本{ほん}］のノズル" }
    };

    private void Dress()
    {
        Panel(R(28, 132, 272, 538));
        Text(R(50, 146, 226, 50), "きせかえるところ", 25, white, false, true);
        for (int slot = 0; slot < GameCopy.Slots.Length; slot++)
        {
            float y = 207 + slot * 72;
            bool selected = dressSlot == slot;
            Rect row = R(44, y, 240, 65);
            Tile(row, selected);
            Color label = selected ? ink : white;
            Text(R(58, y + 2, 86, 59), GameCopy.Slots[slot], 22, label, false, true);
            Text(R(144, y + 2, 122, 59), GameCopy.Clothes[slot, player.Outfit[slot]], 19,
                 selected ? ink : muted, true);
            if (Press(row))
            {
                dressSlot = slot;
                Stage.FaceOutfit(dressSlot == 5);
            }
        }

        Panel(R(892, 378, 280, 406));
        Text(R(914, 390, 234, 54), GameCopy.Slots[dressSlot], 32, white, false, true);
        for (int piece = 0; piece < GameCopy.Clothes.GetLength(1); piece++)
        {
            float y = 456 + piece * 103;
            bool worn = player.Outfit[dressSlot] == piece;
            Color label = worn ? ink : white;
            Rect row = R(908, y, 248, 92);
            Tile(row, worn);
            var thumbnail = R(916, y + 8, 77, 76);
            Plate(thumbnail, new Color32(55, 59, 62, 255), 12);
            if (piece == 0)
                Text(thumbnail, "−", 26, muted, true, true);
            else
                WearPreview(thumbnail, dressSlot, piece);
            Text(R(1003, y + 5, 146, 43), GameCopy.Clothes[dressSlot, piece], 23, label, false, true);
            Text(R(1003, y + 49, 146, 33), worn ? "いまつけている" : DressDetails[dressSlot, piece], 18,
                 worn ? ink : muted);
            if (Press(row) && !worn)
            {
                player.Outfit[dressSlot] = piece;
                PersistPlayer();
                Stage.Show(0, -1, player.Outfit, dress: true);
                Stage.FaceOutfit(dressSlot == 5);
            }
        }

        Rect rotationArea = R(377, 151, 446, 558);
        var input = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive, rotationArea);
        EventType action = input.GetTypeForControl(control);
        if (action == EventType.MouseDown && input.button == 0 && rotationArea.Contains(input.mousePosition))
        {
            GUIUtility.hotControl = control;
            dressDragX = input.mousePosition.x;
            input.Use();
        }
        if (GUIUtility.hotControl == control)
        {
            if (action == EventType.MouseDrag)
            {
                Stage.Turn((input.mousePosition.x - dressDragX) * .75f);
                dressDragX = input.mousePosition.x;
                input.Use();
            }
            else if (action == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                input.Use();
            }
        }

        Plate(R(473, 705, 254, 35), ink, 12);
        Text(R(477, 704, 246, 35), "［左右{さゆう}］になぞってまわす", 18, white, true);
        if (Button(R(473, 749, 254, 62), "くるっとまわす", null, 24))
            Stage.Turn(90);
    }

    private static readonly int[] SettingIcons = { 6, 7, 0, 5, 1, 2, 1, 3, 3, 4 };

    private void Settings()
    {
        BattleSettings shown = dragSettings ?? player.Settings;
        Panel(R(28, 124, 400, 698));
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            var item = GameCopy.Settings[index];
            float y = 144 + index * 65;
            bool selected = setting == index;
            Rect row = R(44, y, 368, 58);
            Tile(row, selected);
            MoveIcon(R(51, y + 7, 43, 43), SettingIcons[index]);
            Text(R(100, y, 217, 56), item.Name, 19, selected ? ink : white, false, selected);
            Text(R(320, y + 5, 86, 46), item.Format(shown.GetValue(index)), 22, selected ? ink : white, true,
                 true);
            if (Press(row))
            {
                setting = index;
                Stage.Preview(setting, shown);
            }
        }

        if (batchRecords.Count > 0 && Button(R(535, 34, 203, 57), "まとめて［対戦{たいせん}］へ", null, 20))
            Go(Page.Batch);
        if (Button(R(747, 34, 195, 57), "［対戦成績{たいせんせいせき}］", null, 22))
            Go(Page.History);
        if (Button(R(951, 34, 221, 57), "［設定{せってい}］を［保存{ほぞん}］", null, 22))
            Go(Page.Presets);
        Plate(R(448, 117, 518, 50), ink, 13);
        Text(R(457, 118, 72, 48), "［実演例{じつえんれい}］", 17, gold, true, true);
        Text(R(535, 118, 419, 48), Stage.PreviewReadout, 21, white);
        if (Button(R(982, 117, 190, 50), "もう［一度{いちど}］［実演{じつえん}］", null, 20))
            Stage.Preview(setting, shown, replay: true);
        Panel(R(448, 441, 724, 381));
        var current = GameCopy.Settings[setting];
        string value = current.Format(shown.GetValue(setting));
        if (setting == 1)
            value += " / " + GameCopy.Element(shown.PlayerElement());
        Text(R(468, 451, 449, 47), current.Name, 28, white, false, true);
        Plate(R(926, 452, 226, 45), gold, 13);
        Text(R(937, 451, 204, 46), value, 28, ink, true, true);

        Text(R(470, 495, 680, 45), GameCopy.SettingConnection(setting, shown), 18, muted);

        const int lastStep = BattleSettings.StepCount - 1;
        int before = shown.GetStep(setting);
        Rect track = R(535, 536, 546, 51);
        float position = track.x + before * track.width / lastStep;
        Plate(R(track.x - 17, track.center.y - 16, track.width + 34, 32), ink, 16);
        Plate(R(track.x - 15, track.center.y - 12, position - track.x + 30, 24), Color.white, 12, racing);
        for (int step = 0; step <= lastStep; step++)
        {
            float x = track.x + step * track.width / lastStep;
            Plate(R(x - 2, track.center.y - 7, 4, 14), step <= before ? ink : muted, 2);
        }
        var handle = R(position - 21, track.center.y - 24, 42, 50);
        Plate(R(handle.x, handle.y + 4, 42, 50), new Color(0, 0, 0, .45f), 13);
        Plate(handle, ink, 13);
        Plate(Inset(handle, 2), dragSettings != null ? gold : muted, 11, graphite);
        var top = Inset(handle, 3);
        top.yMax -= 4;
        Plate(top, dragSettings != null ? gold : white, 10, enamel);
        for (int n = -1; n <= 1; n++)
            Plate(R(position + n * 7 - 2, top.center.y - 9, 4, 18), new Color32(96, 68, 48, 255), 2);

        var input = Event.current;
        Rect touchArea = R(track.x - 21, track.y, track.width + 42, track.height);
        int slider = GUIUtility.GetControlID(FocusType.Passive, touchArea);
        if (dragSettings == null && GUIUtility.hotControl == slider)
            GUIUtility.hotControl = 0;
        EventType action = input.GetTypeForControl(slider);
        int after = before;
        bool releasedSlider = false;
        if (action == EventType.MouseDown && input.button == 0 && touchArea.Contains(input.mousePosition))
        {
            GUIUtility.hotControl = slider;
            dragSettings = shown = player.Settings.Clone();
        }
        if (dragSettings != null && GUIUtility.hotControl == slider &&
            (action == EventType.MouseDown || action == EventType.MouseDrag || action == EventType.MouseUp))
        {
            after =
                Mathf.RoundToInt(Mathf.InverseLerp(track.xMin, track.xMax, input.mousePosition.x) * lastStep);
            releasedSlider = action == EventType.MouseUp;
            if (releasedSlider)
                GUIUtility.hotControl = 0;
            input.Use();
        }
        bool minus = Button(R(465, 537, 48, 49), "−", null, 26, before > 0);
        bool plus = Button(R(1104, 537, 48, 49), "+", null, 24, before < lastStep);
        if (minus || plus)
        {
            RememberAdjustment();
            after = before + (minus ? -1 : 1);
        }
        if (before != after)
        {
            meter.PlayOneShot(stepTap);
            shown.SetStep(setting, after);
            Stage.Preview(setting, shown);
        }
        if (releasedSlider)
        {
            if (after != player.Settings.GetStep(setting))
            {
                RememberAdjustment();
                player.Settings = dragSettings;
                PersistPlayer();
            }
            dragSettings = null;
        }
        if (minus || plus)
            PersistPlayer();

        var limits = BattleSettings.Default();
        limits.SetStep(setting, 0);
        Effects(466, "［小{ちい}］さい［値{あたい}］  " + current.Format(limits.GetValue(setting)),
                current.Effects[0], current.Effects[1]);
        limits.SetStep(setting, lastStep);
        Effects(816, "［大{おお}］きい［値{あたい}］  " + current.Format(limits.GetValue(setting)),
                current.Effects[2], current.Effects[3]);

        if (Button(R(466, 756, 302, 48), "［直前{ちょくぜん}］の［変更{へんこう}］をもどす", null, 20,
                   beforeAdjustment != null))
        {
            player.Settings = beforeAdjustment;
            beforeAdjustment = null;
            setting = lastAdjustedSetting;
            Stage.Preview(setting, player.Settings, replay: true);
            PersistPlayer();
        }
        if (Button(R(785, 756, 367, 48), "この［設定{せってい}］でバトルへ", orange, 22))
            Go(Page.Enemies);
    }

    private void LoadSettings(BattleSettings source)
    {
        RememberAdjustment();
        player.Settings = source.Clone();
        PersistPlayer();
        Go(Page.Settings);
    }

    private void RememberAdjustment()
    {
        beforeAdjustment = player.Settings.Clone();
        lastAdjustedSetting = setting;
    }

    private void Effects(float x, string label, string gain, string cost)
    {
        Plate(R(x, 599, 336, 142), ink, 14);
        Text(R(x + 13, 601, 309, 38), label, 22, gold, false, true);
        Text(R(x + 12, 640, 25, 45), "+", 23, aqua, true, true);
        Text(R(x + 43, 640, 278, 45), gain, 19);
        Text(R(x + 12, 688, 25, 45), "−", 23, coral, true, true);
        Text(R(x + 43, 688, 278, 45), cost, 19, muted);
    }
}
}
