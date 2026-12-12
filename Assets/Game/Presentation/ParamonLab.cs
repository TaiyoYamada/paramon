using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private BattleSettings referenceSettings;
    private int referenceNumber;
    private BattleSettings beforeAdjustment;
    private int lastAdjustedSetting;
    private BattleSettings dragSettings;
    private Texture2D fader;
    private float dressDragX;
    private int dressChangedSlot = -1;
    private float dressChangedAt;
    private static readonly string[,] DressDetails = {
        { "", "つばのある［帽子{ぼうし}］", "［耳{みみ}］を［覆{おお}］う" },
        { "", "［青{あお}］いレンズ", "［口{くち}］を［覆{おお}］う" },
        { "", "ジッパーつき", "［胸{むね}］のプレート" },
        { "", "［短{みじか}］いズボン", "［横{よこ}］にポケット" },
        { "", "［白{しろ}］いひも［靴{ぐつ}］", "［足首{あしくび}］を［覆{おお}］う" },
        { "", "ポケットつき", "2［本{ほん}］のノズル" }
    };

    private void Dress()
    {
        Panel(R(28, 132, 296, 648));
        Text(R(46, 151, 260, 50), "きせかえるところ", 25, white, false, true);
        for (int slot = 0; slot < GameCopy.Slots.Length; slot++)
        {
            float x = 44 + slot % 2 * 137;
            float y = 212 + slot / 2 * 186;
            bool selected = dressSlot == slot;
            int equipped = player.Outfit[slot];
            Rect card = R(x, y, 127, 174);
            Plate(card, selected ? orange : ink, 15);
            Plate(Inset(card, selected ? 2 : 1), Down(card) ? ink : new Color32(48, 56, 64, 255),
                  13, graphite);
            Text(R(x + 10, y + 3, 107, 39), GameCopy.Slots[slot], 21, white, true, true);
            DressThumbnail(R(x + 9, y + 45, 109, 89), slot, equipped);
            if (selected)
            {
                Plate(R(x + 101, y + 50, 21, 21), orange, 10);
                Beam(new Vector2(x + 110, y + 56), new Vector2(x + 115, y + 60), 2, ink);
                Beam(new Vector2(x + 115, y + 60), new Vector2(x + 110, y + 64), 2, ink);
            }
            Text(R(x + 7, y + 136, 113, 32), GameCopy.Clothes[slot, equipped], 18,
                 selected ? white : muted, true, true);
            if (Press(card))
            {
                dressSlot = slot;
                Stage.FaceOutfit(dressSlot == 5);
            }
        }

        Panel(R(876, 132, 296, 648));
        Text(R(894, 149, 128, 54), GameCopy.Slots[dressSlot], 30, white, false, true);
        Text(R(1022, 154, 131, 44), "つけるものを［選{えら}］ぶ", 17, muted, true);
        float change = dressChangedSlot == dressSlot
                           ? Mathf.Clamp01(1 - (Time.unscaledTime - dressChangedAt) / .32f)
                           : 0;
        for (int piece = 0; piece < GameCopy.Clothes.GetLength(1); piece++)
        {
            float y = 212 + piece * 186;
            bool worn = player.Outfit[dressSlot] == piece;
            float pulse = worn ? change * change : 0;
            Rect card = R(892, y, 264, 174);
            Plate(card, worn ? Color.Lerp(orange, white, pulse) : ink, 16);
            Plate(Inset(card, worn ? 2 : 1),
                  worn ? new Color32(78, 58, 44, 255) :
                         Down(card) ? ink : new Color32(48, 56, 64, 255),
                  14, graphite);
            DressThumbnail(R(902, y + 16, 118, 142), dressSlot, piece, pulse);
            Text(R(1030, y + 30, 115, 43), GameCopy.Clothes[dressSlot, piece], 22, white, false, true);
            Text(R(1030, y + 76, 115, 42),
                 piece == 0 ? "はずす" : DressDetails[dressSlot, piece], 17, muted);
            if (worn)
            {
                float badgeY = y + 127 - 5 * pulse;
                Plate(R(1028, badgeY, 117, 31), Color.Lerp(orange, white, pulse), 9);
                Beam(new Vector2(1035, badgeY + 15), new Vector2(1039, badgeY + 19), 2.5f, ink);
                Beam(new Vector2(1039, badgeY + 19), new Vector2(1046, badgeY + 11), 2.5f, ink);
                Text(R(1049, badgeY, 92, 31), piece == 0 ? "はずしている" : "つけている", 15,
                     ink, true, true);
            }
            if (Press(card) && !worn)
            {
                player.Outfit[dressSlot] = piece;
                dressChangedSlot = dressSlot;
                dressChangedAt = Time.unscaledTime;
                PersistPlayer();
                Stage.Show(0, -1, player.Outfit, dress: true);
                Stage.FaceOutfit(dressSlot == 5);
                Stage.React();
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

    private void DressThumbnail(Rect tray, int slot, int piece, float pulse = 0)
    {
        Plate(tray, new Color32(91, 105, 112, 255), 12, graphite);
        Plate(Inset(tray, 1), new Color32(76, 85, 89, 255), 11, graphite);
        if (piece == 0)
        {
            float x = tray.center.x;
            float y = tray.center.y;
            Plate(R(x - 22, y - 22, 44, 44), muted, 22);
            Plate(R(x - 20, y - 20, 40, 40), new Color32(51, 61, 69, 255), 20);
            Plate(R(x - 8, y - 1.5f, 16, 3), muted, 1.5f);
            return;
        }

        Rect preview = Inset(tray, 1 - 2 * pulse);
        preview.y -= 2 * pulse;
        WearPreview(preview, slot, piece);
    }

    private static readonly int[] SettingIcons = { 6, 7, 0, 5, 1, 2, 1, 3, 3, 4 };

    private void Settings()
    {
        BattleSettings shown = dragSettings ?? player.Settings;
        Panel(R(28, 124, 400, 698));
        bool comparing = referenceSettings != null;
        int changed = 0;
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            var item = GameCopy.Settings[index];
            float y = comparing ? 193 + index * 61 : 144 + index * 65;
            bool selected = setting == index;
            Rect row = R(44, y, 368, comparing ? 56 : 58);
            Tile(row, selected);
            MoveIcon(R(51, y + 7, 43, 43), SettingIcons[index]);
            Text(R(100, y, 213, 56), item.Name, 19, selected ? ink : white, false, selected);
            Text(R(316, y + 5, 74, 46), item.Format(shown.GetValue(index)), 22, selected ? ink : white, true,
                 true);
            if (comparing && referenceSettings.GetStep(index) != shown.GetStep(index))
            {
                changed++;
                Plate(R(46, y + 8, 5, 40), selected ? ink : aqua, 2.5f);
                Plate(R(394, y + 22, 11, 11), selected ? ink : aqua, 5.5f);
            }
            else if (selected)
                Text(R(391, y + 4, 15, 47), "▶", 12, ink, true, true);
            if (Press(row))
            {
                setting = index;
                Stage.Preview(setting, shown);
            }
        }

        if (comparing)
        {
            Plate(R(44, 141, 368, 45), ink, 10);
            Text(R(56, 141, 194, 45), $"［記録{{きろく}}］ #{referenceNumber} から", 21, white, false, true);
            Text(R(249, 141, 154, 45), $"{changed} か［所{{しょ}}］［変更{{へんこう}}］", 21, aqua, true, true);
        }

        if (batchRecords.Count > 0 && Button(R(535, 34, 203, 57), "まとめて［対戦{たいせん}］へ", null, 20))
            Go(Page.Batch);
        if (Button(R(747, 34, 195, 57), "［対戦成績{たいせんせいせき}］", null, 22))
            Go(Page.History);
        if (Button(R(951, 34, 221, 57), "［設定{せってい}］を［保存{ほぞん}］", null, 22))
            Go(Page.Presets);
        Plate(R(448, 117, 518, 50), ink, 13);
        Text(R(456, 118, 103, 48), "［動{うご}］きの［例{れい}］", 17, gold, true, true);
        Text(R(569, 118, 385, 48), Stage.PreviewReadout, 20, white);
        if (Button(R(982, 117, 190, 50), "もう［一度{いちど}］［実演{じつえん}］", null, 20))
            Stage.Preview(setting, shown, replay: true);
        Panel(R(448, 441, 724, 381));
        var current = GameCopy.Settings[setting];
        const int lastStep = BattleSettings.StepCount - 1;
        int before = shown.GetStep(setting);
        BattleSettings previousSettings = referenceSettings ?? (dragSettings != null ? player.Settings : beforeAdjustment);
        int previous = previousSettings?.GetStep(setting) ?? before;
        bool showPrevious = previous != before;

        Text(R(468, 454, 341, 47), current.Name, 27, white, false, true);
        if (showPrevious)
        {
            Text(R(814, 453, 80, 48), comparing ? "［記録{きろく}］" : "［変更前{へんこうまえ}］",
                 20, comparing ? aqua : muted, true, true);
            Text(R(895, 453, 78, 48), current.Format(previousSettings.GetValue(setting)), 22, white, true, true);
            Text(R(974, 456, 26, 45), "→", 21, muted, true, true);
        }
        Rect readout = R(1004, 454, 148, 47);
        Plate(readout, new Color32(132, 103, 77, 255), 10, graphite);
        Plate(Inset(readout, 1.5f), ink, 9);
        Plate(Inset(readout, 3), new Color32(52, 40, 33, 255), 7, graphite);
        Plate(R(readout.x + 7, readout.y + 12, 3, 23), orange, 1.5f, enamel);
        Text(R(1014, 453, 128, 49), current.Format(shown.GetValue(setting)), 32,
             new Color32(255, 231, 174, 255), true, true);
        Rect connection = R(468, 502, 684, 38);
        if (setting == 1)
        {
            ElementMark(R(464, 498, 43, 43), shown.PlayerElement());
            connection.xMin += 44;
        }
        Text(connection, GameCopy.SettingConnection(setting, shown), 19, white);

        Rect track = R(554, 543, 511, 60);
        float position = track.x + before * track.width / lastStep;
        Rect groove = R(track.x - 20, track.center.y - 15, track.width + 40, 30);
        Plate(groove, new Color32(108, 114, 119, 255), 15, graphite);
        Plate(Inset(groove, 1.5f), new Color32(11, 15, 23, 255), 14);
        Plate(R(track.x - 13, track.center.y - 3, position - track.x + 13, 6),
              new Color32(161, 72, 24, 255), 3, enamel);
        Plate(R(track.x - 12, track.center.y - 1, position - track.x + 12, 2), orange, 1, enamel);
        for (int step = 0; step <= lastStep; step++)
        {
            float x = track.x + step * track.width / lastStep;
            bool lit = step <= before;
            Plate(R(x - 3, track.center.y - 8, 6, 16),
                  lit ? new Color32(152, 74, 29, 255) : slate, 3);
            Plate(R(x - 1.5f, track.center.y - 6, 3, 12),
                  lit ? new Color32(255, 225, 159, 255) : muted, 1.5f, enamel);
        }
        if (showPrevious)
        {
            float mark = track.x + previous * track.width / lastStep;
            Plate(R(mark - 1, track.center.y + 16, 2, 8), comparing ? aqua : muted, 1);
            Plate(R(mark - 7, track.center.y + 21, 14, 5), comparing ? aqua : muted, 2.5f);
            Plate(R(mark - 5, track.center.y + 23, 10, 1), ink, .5f);
        }
        Fader(R(position - 23.5f, track.center.y - 25, 47, 50), dragSettings != null);

        var input = Event.current;
        Rect touchArea = R(track.x - 23, track.y, track.width + 46, track.height);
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
        bool minus = Button(R(467, 545, 57, 55), "−", null, 26, before > 0, playSound: false);
        bool plus = Button(R(1095, 545, 57, 55), "+", null, 24, before < lastStep, playSound: false);
        if (minus || plus)
        {
            RememberAdjustment();
            after = before + (minus ? -1 : 1);
        }
        if (before != after)
        {
            PlayStepSound(after);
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

    private void Fader(Rect rect, bool pressed)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        fader ??= Resources.Load<Texture2D>("Fader");
        GUI.DrawTextureWithTexCoords(rect, fader, R(pressed ? .5f : 0, 0, .5f, 1));
    }

    private void LoadSettings(BattleSettings source, int recordNumber = 0)
    {
        referenceSettings = recordNumber > 0 ? source : null;
        referenceNumber = recordNumber;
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
        Plate(R(x, 610, 336, 132), ink, 12);
        Text(R(x + 13, 612, 310, 36), label, 21, gold, false, true);
        Plate(R(x + 13, 650, 310, 1), slate, 0);
        Text(R(x + 12, 651, 26, 41), "+", 23, aqua, true, true);
        Text(R(x + 45, 651, 278, 41), gain, 19);
        Text(R(x + 12, 695, 26, 41), "−", 23, coral, true, true);
        Text(R(x + 45, 695, 278, 41), cost, 19, white);
    }
}
}
