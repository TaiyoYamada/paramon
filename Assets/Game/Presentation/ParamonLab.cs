using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private int referenceNumber;
    private int? undoReference;
    private BattleSettings beforeAdjustment;
    private int lastAdjustedSetting;
    private BattleSettings dragSettings;
    private float thumbOffset;
    private float stepChangedAt = -1;
    private int litSetting;
    private int previewShotsPlayed = -1;
    private BattleSettings previousPreview;
    private Texture2D throttle;
    private Texture2D wardrobeKeys, fittings, turnArrows;
    private float rotationDragX;
    private int dressChangedSlot = -1;
    private float dressChangedAt;
    private static string[,] DressDetails { get; set; }

    private void Dress()
    {
        wardrobeKeys ??= Resources.Load<Texture2D>("Wardrobe");
        fittings ??= Resources.Load<Texture2D>("Fittings");
        if (Button(R(877, 24, 145, 76), L.T("lab.full_view"), Stage.Inspecting ? slate : gold, 23))
            Stage.InspectOutfit(-1);
        if (Button(R(1026, 24, 146, 76), L.T("lab.zoom"), Stage.Inspecting ? gold : slate, 23))
            Stage.InspectOutfit(dressSlot);

        Panel(R(28, 132, 296, 648));
        Text(R(46, 151, 260, 50), L.T("lab.outfit_preview"), 25, white, false, true);
        for (int slot = 0; slot < GameCopy.Slots.Length; slot++)
        {
            float x = 44 + slot % 2 * 137;
            float y = 212 + slot / 2 * 186;
            bool selected = dressSlot == slot;
            int equipped = player.Outfit[slot];
            Rect card = R(x, y, 127, 174);
            y += InstrumentKey(card, wardrobeKeys, selected);
            Text(R(x + 10, y + 5, 107, 39), GameCopy.Slots[slot], 21, selected ? gold : white, true, true);
            DressThumbnail(R(x + 9, y + 45, 109, 89), slot, equipped);
            if (selected)
            {
                Plate(R(x + 101, y + 50, 21, 21), orange, 10);
                Beam(new Vector2(x + 110, y + 56), new Vector2(x + 115, y + 60), 2, ink);
                Beam(new Vector2(x + 115, y + 60), new Vector2(x + 110, y + 64), 2, ink);
            }
            Text(R(x + 7, y + 136, 113, 32), GameCopy.Clothes[slot, equipped], 18, selected ? white : muted,
                 true, true);
            if (Press(card))
            {
                dressSlot = slot;
                Stage.FaceOutfit(dressSlot);
            }
        }

        Panel(R(876, 132, 296, 648));
        Text(R(894, 149, 128, 54), GameCopy.Slots[dressSlot], 30, white, false, true);
        Text(R(1022, 154, 131, 44), L.T("lab.pick_an_item"), 17, muted, true);
        float change = dressChangedSlot == dressSlot
                           ? Mathf.Clamp01(1 - (Time.unscaledTime - dressChangedAt) / .32f)
                           : 0;
        for (int piece = 0; piece < GameCopy.Clothes.GetLength(1); piece++)
        {
            float y = 212 + piece * 186;
            bool worn = player.Outfit[dressSlot] == piece;
            float pulse = worn ? change * change : 0;
            Rect card = R(892, y, 264, 174);
            y += InstrumentKey(card, fittings, worn);
            DressThumbnail(R(902, y + 16, 118, 142), dressSlot, piece, pulse);
            Text(R(1030, y + 30, 115, 43), GameCopy.Clothes[dressSlot, piece], 22, white, false, true);
            Text(R(1030, y + 76, 115, 42), piece == 0 ? L.T("lab.remove") : DressDetails[dressSlot, piece],
                 17, muted);
            if (worn)
            {
                float badgeY = y + 127 - 5 * pulse;
                Plate(R(1028, badgeY, 117, 31), Color.Lerp(orange, white, pulse), 9);
                Beam(new Vector2(1035, badgeY + 15), new Vector2(1039, badgeY + 19), 2.5f, ink);
                Beam(new Vector2(1039, badgeY + 19), new Vector2(1046, badgeY + 11), 2.5f, ink);
                Text(R(1049, badgeY, 92, 31), piece == 0 ? L.T("lab.off") : L.T("lab.on"), 15, ink, true,
                     true);
            }
            if (Press(card, playSound: worn) && !worn)
            {
                PlayGear(piece == 0 ? release : latch);
                player.Outfit[dressSlot] = piece;
                dressChangedSlot = dressSlot;
                dressChangedAt = Time.unscaledTime;
                PersistPlayer();
                Stage.Show(0, -1, player.Outfit, dress: true);
                Stage.React(dressSlot);
            }
        }

        RotateModel(R(327, 110, 546, 594));
        Plate(R(465, 704, 270, 36), ink, 12);
        Text(R(469, 704, 262, 35), L.T("lab.swipe_to_turn"), 18, white, true);
        TurnKey(R(376, 748, 218, 68), true, true);
        TurnKey(R(606, 748, 218, 68), false, true);
    }

    private void TurnKey(Rect area, bool left, bool labeled)
    {
        if (Press(area))
            Stage.Turn(left ? 90 : -90);
        Rect key = Key(area, slate, Down(area));
        if (Event.current.type != EventType.Repaint)
            return;
        turnArrows ??= Resources.Load<Texture2D>("Turn");
        float x = labeled ? (left ? key.x + 6 : key.xMax - 64) : key.center.x - 29;
        GUI.DrawTextureWithTexCoords(R(x, key.center.y - 23, 58, 46), turnArrows,
                                     R(left ? 0 : .5f, 0, .5f, 1));
        if (labeled)
            Text(R(key.x + (left ? 61 : 3), key.y, key.width - 64, key.height),
                 left ? L.T("lab.turn_left") : L.T("lab.turn_right"), 22, white, true, true);
    }

    private void RotateModel(Rect rotationArea)
    {
        var input = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive, rotationArea);
        EventType action = input.GetTypeForControl(control);
        if (action == EventType.MouseDown && input.button == 0 && rotationArea.Contains(input.mousePosition))
        {
            GUIUtility.hotControl = control;
            rotationDragX = input.mousePosition.x;
            input.Use();
        }
        if (GUIUtility.hotControl == control)
        {
            if (action == EventType.MouseDrag)
            {
                Stage.Turn((rotationDragX - input.mousePosition.x) * (Stage.Inspecting ? .42f : .75f));
                rotationDragX = input.mousePosition.x;
                input.Use();
            }
            else if (action == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                input.Use();
            }
        }
    }

    private void DressThumbnail(Rect tray, int slot, int piece, float pulse = 0)
    {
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

    private static int[] SettingIcons { get; set; }

    private void DemonstrationScale()
    {
        int index = Stage.PreviewIndex;
        if (Event.current.type != EventType.Repaint || index < 0)
            return;

        float value = Stage.PreviewValue;
        float limit = Stage.PreviewLimit;
        if (index == 0 || index == 5)
        {
            // 実演のカメラが動いている間も、目盛りの端を足元に合わせる。
            var toCanvas = GUI.matrix.inverse;
            Vector2 Point(Vector3 pixel) =>
                toCanvas.MultiplyPoint3x4(new Vector3(pixel.x, Screen.height - pixel.y, 0));
            Vector2 start = Point(Stage.PreviewStart);
            Vector2 end = Point(Stage.PreviewEnd);
            if (start.x > end.x)
                (start, end) = (end, start);
            if (start.x < 454 || end.x > 1166)
                return;
            float y = Mathf.Clamp(Mathf.Max(start.y, end.y) + 23, 388, 416);
            Vector2 left = new Vector2(start.x, y - Mathf.Clamp(end.y - start.y, 0, 25));
            Vector2 right = new Vector2(end.x, y - Mathf.Clamp(start.y - end.y, 0, 25));
            if (right.x > left.x + 1)
            {
                Beam(left, right, 8, ink);
                Beam(left, right, 3, gold);
            }
            void Stop(Vector2 point)
            {
                Plate(R(point.x - 5, point.y - 12, 10, 24), ink, 4);
                Plate(R(point.x - 2, point.y - 9, 4, 18), gold, 2);
            }
            Stop(left);
            Stop(right);
            float center = index == 0 && right.x - left.x > 115 ? (right.x + left.x) * .5f
                           : right.x < 1056                     ? right.x + 59
                                                                : left.x - 59;
            var label = R(center - 45, y - 17, 90, 34);
            Plate(label, ink, 12);
            Text(label, $"{value:0.0} m", 21, gold, true, true);
            return;
        }

        const float middle = 810;
        if (index == 2)
        {
            int count = Mathf.RoundToInt(limit);
            float width = count * 31;
            Plate(R(middle - width / 2 - 8, 396, width + 16, 38), ink, 16);
            for (int i = 0; i < count; i++)
            {
                float x = middle - width / 2 + i * 31;
                bool fired = i < value;
                Plate(R(x + 4, 403, 24, 24), fired ? gold : slate, 12, graphite);
                Text(R(x, 397, 32, 35), (i + 1).ToString(), 15, fired ? ink : white, true, true);
            }
            return;
        }

        if (index == 3 || index == 4)
        {
            var prediction = R(610, 392, 400, 42);
            Plate(prediction, ink, 14);
            Text(R(620, 393, 169, 40), L.F("lab.incoming", value), 18, white, true, true);
            string sign = value < limit ? "＜" : value > limit ? "＞" : "＝";
            Text(R(790, 392, 40, 42), sign, 26, value >= limit ? aqua : gold, true, true);
            Text(R(833, 393, 160, 40), L.F("lab.guard_at", limit), 18, aqua, true, true);
            return;
        }

        bool health = index == 7 || index == 8;
        bool energy = index == 9;
        float capacity = health ? BattleSimulation.MaxHp : energy ? BattleSimulation.MaxAmmo : limit;
        Color color = health || index == 6 ? aqua : gold;
        var back = R(648, 397, 324, 36);
        Plate(back, ink, 14);
        var track = R(660, 409, 211, 12);
        Gauge(track, value, capacity, color);
        if (health)
        {
            float x = track.x + track.width * limit / capacity;
            Plate(R(x - 4, 403, 8, 24), ink, 3);
            Plate(R(x - 2, 405, 4, 20), gold, 2);
        }
        else if (energy)
        {
            for (int i = 1; i < capacity; i++)
                Fill(R(track.x + i * track.width / capacity - 1, 407, 2, 16), ink);
        }
        string amount = health   ? $"HP {value:0.#}"
                        : energy ? $"{value:0} / {capacity:0}"
                                 : L.F("lab.s", value);
        Text(R(875, 397, 88, 36), amount, 18, color, true, true);
    }

    private void Settings()
    {
        BattleSettings shown = dragSettings ?? player.Settings;
        Panel(R(28, 124, 400, 698));
        Record source = ReferenceRecord;
        bool canRepeat = CurrentEnemy(source);
        var referenceSettings = source?.Settings;
        bool comparing = referenceSettings != null;
        int changed = 0;
        for (int index = 0; index < GameCopy.Settings.Length; index++)
        {
            var item = GameCopy.Settings[index];
            float y = comparing ? 193 + index * 61 : 144 + index * 65;
            bool selected = setting == index;
            Rect row = R(44, y, 368, comparing ? 56 : 58);
            adjusters ??= Resources.Load<Texture2D>("Adjusters");
            float center = row.center.y - 1 + InstrumentKey(row, adjusters, selected);
            MoveIcon(R(53, center - 20, 40, 40), SettingIcons[index]);
            Text(R(100, center - 24, 211, 48), item.Name, 19, selected ? ink : white, false, selected);
            Text(R(316, center - 21, 74, 42), item.Values[shown.GetStep(index)], 22, selected ? gold : white,
                 true, true);
            if (comparing && referenceSettings.GetStep(index) != shown.GetStep(index))
            {
                changed++;
                Plate(R(46, center - 21, 15, 15), ink, 7.5f);
                Plate(R(48, center - 19, 11, 11), aqua, 5.5f, graphite);
            }
            if (selected)
                Text(R(392, center - 21, 15, 42), "▶", 12, ink, true, true);
            if (Press(row))
            {
                previewShotsPlayed = -1;
                setting = index;
                previousPreview = null;
                Stage.Preview(setting, shown);
            }
        }

        if (comparing)
        {
            Plate(R(44, 141, 368, 45), ink, 10);
            string record = canRepeat ? L.F("match.log", referenceNumber, source.DisplayName)
                                      : L.F("lab.from_log", referenceNumber);
            Text(R(55, 141, 218, 45), record, 19, white, false, true);
            Plate(R(279, 158, 11, 11), aqua, 5.5f, graphite);
            Text(R(294, 141, 112, 45), L.F("lab.changed", changed), 18, aqua, true, true);
        }

        if (batchRecords.Count > 0 && Button(R(535, 34, 203, 57), L.T("lab.go_to_batch"), null, 20))
            Go(Page.Batch);
        if (Button(R(747, 34, 195, 57), L.T("batch.battle_log"), null, 22))
            Go(Page.History);
        if (Button(R(951, 34, 221, 57), L.T("lab.save_preset"), null, 22))
            Go(Page.Presets);
        Plate(R(448, 117, 518, 50), ink, 13);
        string example = setting == 5 ? L.T("lab.movement_preview") : L.T("lab.action_preview");
        Text(R(456, 118, 103, 48), example, 17, gold, true, true);
        Text(R(569, 118, 385, 48), Stage.PreviewReadout, 20, white);
        DemonstrationScale();
        Panel(R(448, 441, 724, 381));
        var current = GameCopy.Settings[setting];
        const int lastStep = BattleSettings.StepCount - 1;
        int before = shown.GetStep(setting);
        BattleSettings previousSettings =
            referenceSettings ?? (dragSettings != null ? player.Settings : beforeAdjustment);
        int previous = previousSettings?.GetStep(setting) ?? before;
        bool showPrevious = previous != before;

        Text(R(468, 454, 341, 47), current.Name, 27, white, false, true);
        if (showPrevious)
        {
            Text(R(814, 453, 80, 48), comparing ? L.T("lab.saved") : L.T("lab.before"), 20,
                 comparing ? aqua : muted, true, true);
            Text(R(895, 453, 78, 48), current.Values[previous], 22, previousPreview != null ? aqua : white,
                 true, true);
            Text(R(974, 456, 26, 45), "→", 21, muted, true, true);
        }
        Rect readout = R(1004, 454, 148, 47);
        Plate(readout, new Color32(210, 146, 69, 255), 10, graphite);
        Plate(Inset(readout, 1.5f), ink, 9);
        Plate(Inset(readout, 3), new Color32(35, 46, 64, 255), 7, graphite);
        Plate(R(readout.x + 7, readout.y + 12, 3, 23), orange, 1.5f, enamel);
        Text(R(1014, 453, 128, 49), current.Values[before], 32, gold, true, true);
        BattleSettings demonstrated = previousPreview ?? shown;
        Rect connection = R(468, 502, 684, 38);
        if (setting == 1)
        {
            ElementMark(R(464, 498, 43, 43), demonstrated.PlayerElement());
            connection.xMin += 44;
        }
        Text(connection, GameCopy.SettingConnection(setting, demonstrated), 19,
             previousPreview != null ? aqua : white);

        Rect track = R(554, 543, 511, 60);
        float spacing = track.width / lastStep;
        float position = track.x + before * spacing;
        if (dragSettings != null)
            position += thumbOffset;
        if (Event.current.type == EventType.Repaint)
        {
            throttle ??= Resources.Load<Texture2D>("Throttle");
            var rail = R(track.x - 24.5f, track.center.y - 27, 560, 54);
            const float fraction = 560f / 612;
            GUI.DrawTextureWithTexCoords(rail, throttle, R(0, .5f, fraction, .5f));
            float lit = position - rail.x;
            GUI.DrawTextureWithTexCoords(R(rail.x, rail.y, lit, rail.height), throttle,
                                         R(0, 0, lit / 612, .5f));
            // 指でつまみを覆っても、光っている区間と値の位置が読める。
            if (before > 0)
            {
                Plate(R(track.x, track.center.y - 2, position - track.x, 4), orange, 2, enamel);
                for (int tick = 0; tick < before; tick++)
                    Plate(R(track.x + tick * spacing - 2, track.center.y - 5, 4, 10), gold, 2, enamel);
            }
            float size = dragSettings != null ? 64 : 56;
            GUI.DrawTextureWithTexCoords(
                R(position - size / 2, track.center.y - size / 2 - 1, size, size + 2), throttle,
                R(fraction, dragSettings != null ? 0 : .5f, 52f / 612, .5f));
            float age = (Time.unscaledTime - stepChangedAt) / .14f;
            if (setting == litSetting && age < 1)
            {
                // つまみは指から遅らせず、目盛りが変わった瞬間に縁だけを光らせる。
                Color tint = GUI.color;
                GUI.color = new Color(1, .92f, .65f, 1 - age);
                GUI.DrawTextureWithTexCoords(R(position - 16, track.center.y - 17, 32, 24), reflection,
                                             R(.32f - age * .9f, 0, 1, 1));
                GUI.color = tint;
            }
        }
        if (showPrevious)
        {
            float mark = track.x + previous * track.width / lastStep;
            Color reference = comparing ? aqua : muted;
            Plate(R(mark - 2, track.center.y + 11, 4, 12), reference, 2);
            Plate(R(mark - 9, track.center.y + 20, 18, 7), reference, 3.5f);
            Plate(R(mark - 5, track.center.y + 23, 10, 1), ink, .5f);
        }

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
            previewShotsPlayed = -1;
            GUIUtility.hotControl = slider;
            if (previousPreview != null)
            {
                previousPreview = null;
                Stage.Preview(setting, player.Settings);
            }
            dragSettings = shown = player.Settings.Clone();
        }
        if (dragSettings != null && GUIUtility.hotControl == slider &&
            (action == EventType.MouseDown || action == EventType.MouseDrag || action == EventType.MouseUp))
        {
            float finger = Mathf.Clamp(input.mousePosition.x - track.x, 0, track.width);
            // 指を離すときの小さな揺れで、直前の目盛りに戻って音と実演が繰り返されるのを防ぐ。
            const float margin = 5;
            if (action == EventType.MouseDown ||
                Mathf.Abs(finger - before * spacing) > spacing * .5f + margin)
                after = Mathf.RoundToInt(finger / spacing);
            thumbOffset = Mathf.Clamp((finger - after * spacing) * .18f, -margin, margin);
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
            stepChangedAt = Time.unscaledTime;
            litSetting = setting;
            previewShotsPlayed = -1;
            previousPreview = null;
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

        Effects(466, current.Lower, current.Effects[0], current.Effects[1]);
        Effects(816, current.Higher, current.Effects[2], current.Effects[3]);

        // 変更でキーが増減しても、ドラッグ中のスライダーのコントロールIDを変えない。
        bool old = showPrevious && Button(R(976, 117, 95, 51), L.T("lab.old_value"),
                                          previousPreview != null ? aqua : slate, 19);
        bool now = showPrevious ? Button(R(1077, 117, 95, 51), L.T("lab.new_value"),
                                         previousPreview == null ? gold : slate, 19)
                                : Button(R(982, 117, 190, 51), L.T("lab.play_again"), null, 20);
        if (old || now)
        {
            previousPreview = null;
            if (old)
            {
                // 他の9項目を固定したまま、選んだ1項目の違いだけを見せる。
                previousPreview = shown.Clone();
                previousPreview.SetStep(setting, previous);
            }
            Stage.Preview(setting, previousPreview ?? shown, replay: true);
            previewShotsPlayed = setting == 1 || setting == 2 ? 0 : -1;
        }

        if (Button(R(466, 752, canRepeat ? 141 : 302, 54),
                   canRepeat ? L.T("lab.undo") : L.T("lab.undo_last_change"), null, 20,
                   beforeAdjustment != null))
        {
            previewShotsPlayed = -1;
            player.Settings = beforeAdjustment;
            beforeAdjustment = null;
            previousPreview = null;
            referenceNumber = undoReference ?? referenceNumber;
            undoReference = null;
            setting = lastAdjustedSetting;
            Stage.Preview(setting, player.Settings, replay: true);
            PersistPlayer();
        }
        if (canRepeat)
        {
            if (Button(R(616, 752, 209, 54), L.T("lab.choose_enemy"), null, 20))
                Go(Page.Enemies);
            var rematch = R(834, 752, 318, 54);
            var key = Key(rematch, orange, Down(rematch));
            Portrait(R(key.x + 7, key.center.y - 20, 40, 40), source.Enemy + 1);
            Text(R(key.x + 53, key.y, key.width - 62, key.height), L.T("lab.run_again"), 21, ink, true, true);
            if (Press(rematch, true))
            {
                enemy = source.Enemy;
                arena = source.Arena;
                StartSolo(source.Seed);
            }
        }
        else if (Button(R(785, 752, 367, 54), L.T("lab.battle_with_these_settings"), orange, 22))
            Go(Page.Enemies);

        if (previewShotsPlayed >= 0 && Event.current.type == EventType.Repaint)
        {
            int shots = Stage.PreviewFirstCycleShots;
            if (shots > previewShotsPlayed && !meter.mute)
                meter.PlayOneShot(launches[(int)(previousPreview ?? shown).PlayerElement()], .56f);
            previewShotsPlayed = shots;
        }
    }

    private void LoadSettings(BattleSettings source, int recordNumber = 0, TrainingReport report = null)
    {
        RememberAdjustment();
        undoReference = referenceNumber;
        referenceNumber = recordNumber;
        player.Settings = source.Normalized();
        player.Report = report;
        ResetDraft();
        PersistPlayer();
        Go(Page.Learning);
    }

    private void RememberAdjustment()
    {
        beforeAdjustment = player.Settings.Clone();
        undoReference = null;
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
    internal static void RefreshClothes()
    {
        DressDetails = new string[,] { { "", L.T("lab.brimmed_cap"), L.T("lab.black_shell") },
                                       { "", L.T("lab.orange_trim"), L.T("lab.chin_filter") },
                                       { "", L.T("lab.zip_front"), L.T("lab.chest_plate") },
                                       { "", L.T("lab.shorts"), L.T("lab.side_pockets") },
                                       { "", L.T("lab.white_laces"), L.T("lab.ankle_boots") },
                                       { "", L.T("lab.with_pockets"), L.T("lab.twin_nozzles") } };
        SettingIcons = new int[] { 6, 7, 0, 5, 1, 2, 10, 3, 11, 4 };
    }
}
}
