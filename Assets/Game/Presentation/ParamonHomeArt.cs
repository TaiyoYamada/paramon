using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private enum HomeIcon
    {
        Style,
        Notebook,
        Settings,
        Players
    }

    private readonly Texture2D[,] wardrobe = new Texture2D[6, 3];
    private Texture2D moves, balloon, battleBadges, crest, dock;

    private void WearPreview(Rect rect, int slot, int option)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var texture = wardrobe[slot, option] ??= Resources.Load<Texture2D>($"Portraits/Wear{slot}{option}");
        if (texture)
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
    }

    private void MoveIcon(Rect rect, int tile)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (tile == 4 || tile == 9)
        {
            battleBadges ??= Resources.Load<Texture2D>("BattleBadges");
            GUI.DrawTextureWithTexCoords(rect, battleBadges, R(tile == 4 ? 0 : .5f, 0, .5f, 1));
            return;
        }
        moves ??= Resources.Load<Texture2D>("Moves");
        GUI.DrawTextureWithTexCoords(rect, moves, R(tile % 3 / 3f, (2 - tile / 3) / 3f, 1f / 3, 1f / 3));
    }

    private void Home()
    {
        float age = Capture.MotionTime >= 0 ? Capture.MotionTime : Time.unscaledTime - entered;
        float intro = capture && Capture.MotionTime < 0 ? .4f : age;
        float motionScale = Mathf.Min(1, 1 / GUI.matrix.m00);
        if (Event.current.type == EventType.Repaint)
        {
            float x = 28 - 14 * motionScale * HomeSettle(intro, 0, .20f);
            GUI.DrawTexture(R(x, 1, 423, 141), wordmark, ScaleMode.ScaleToFit);
        }
        if (Press(R(393, 102, 312, 579), playSound: false))
        {
            Stage.React();
            PlayGear(visorReply);
        }

        Rect prompt = R(705, 127, 360, 120);
        bool openSettings = Press(prompt);
        if (Event.current.type == EventType.Repaint)
        {
            balloon ??= Resources.Load<Texture2D>("Balloon");
            bool editing = Down(prompt);
            float press = editing ? 5 : 0;
            var resting = GUI.matrix;
            float spring = motionScale * HomeSettle(intro, .20f, .18f, spring: true);
            if (spring != 0)
            {
                // 横幅を保つと、弾む間もルビの文字サイズが変わらない。
                var tip = new Vector3(prompt.x + 5, prompt.y + 79 + press, 0);
                var scale = new Vector3(1, 1 - .095f * spring, 1);
                GUI.matrix =
                    resting * Matrix4x4.TRS(tip, Quaternion.identity, scale) * Matrix4x4.Translate(-tip);
            }
            // 影の余白だけを広げて、本体と文字の位置をそろえる。
            GUI.DrawTexture(R(prompt.x - 36, prompt.y + press - 36, 432, 192), balloon);
            Text(R(754, 137 + press, 291, 43), GameCopy.Questions[setting], 22, ink, true, true);
            MoveIcon(R(772, 182 + press, 43, 43), SettingIcons[setting]);
            string value = GameCopy.Settings[setting].Format(player.Settings.GetValue(setting));
            if (setting == 3 || setting == 4)
                value += L.T("homeart.or_more");
            Text(R(816, 177 + press, 99, 53), value, 27, ink, true, true);
            Rect edit = Key(R(924, 181 + press, 107, 48), gold, editing);
            Text(edit, L.T("homeart.edit"), 20, ink, true, true);
            GUI.matrix = resting;
        }
        if (openSettings)
            Go(Page.Settings);

        if (HomeTool(R(38, 184, 186, 190), HomeIcon.Style, L.T("homeart.outfit"),
                     -12 * motionScale * HomeSettle(intro, .055f, .20f)))
            Go(Page.Dress);
        if (HomeTool(R(38, 394, 186, 190), HomeIcon.Notebook, L.T("batch.battle_log"),
                     -12 * motionScale * HomeSettle(intro, .10f, .20f)))
            Go(Page.History);

        var options = R(878, 28, 190, 76);
        if (Button(options, L.T("options.title"), slate, 26))
            Go(Page.Options);
        Rect sound = R(1086, 28, 84, 76);
        if (Press(sound, playSound: false))
        {
            meter.mute = !meter.mute;
            if (!meter.mute)
                PlayTap(false);
            if (!capture)
                PlayerPrefs.SetInt("Paramon.Muted", meter.mute ? 1 : 0);
        }
        var speaker = Key(sound, slate, Down(sound)).center;
        NavigationIcon(R(speaker.x - 26, speaker.y - 26, 52, 52), meter.mute ? 1 : 0);

        float rise = 14 * motionScale;
        if (HomeAction(R(28, 714, 329, 102), L.T("homeart.local_play"), slate, 25, HomeIcon.Players,
                       rise * HomeSettle(intro, .12f, .18f, spring: true), age))
            OpenMultiplayer();
        if (HomeAction(R(372, 714, 338, 102), L.T("batch.tune"), white, 26, HomeIcon.Settings,
                       rise * HomeSettle(intro, .145f, .18f, spring: true), age))
            Go(Page.Settings);
        if (HomeAction(R(725, 690, 447, 126), L.T("homeart.practice"), orange, 40, null,
                       rise * HomeSettle(intro, .17f, .18f, spring: true), age))
            Go(Page.Enemies);
    }

    private static float HomeSettle(float age, float delay, float duration, bool spring = false)
    {
        float phase = Mathf.Clamp01((age - delay) / duration);
        float remaining = 1 - phase;
        float bounce = spring ? 1.25f * Mathf.Sin(phase * Mathf.PI) : 0;
        return remaining * remaining * (remaining - bounce);
    }

    private bool HomeAction(Rect rect, string label, Color face, int size, HomeIcon? symbol, float offset,
                            float age)
    {
        // 表示位置から押し始めても、止まるまで同じ範囲で指を離せるようにする。
        var hit = R(rect.x, rect.y - 4, rect.width, rect.height + 18);
        bool clicked = Press(hit, face != slate);
        if (Event.current.type != EventType.Repaint)
            return clicked;

        // 入力と火花の座標を固定したまま、見た目だけを動かす。
        bool pushed = Down(hit);
        var resting = GUI.matrix;
        GUI.matrix *= Matrix4x4.Translate(Vector3.up * offset);
        Rect content = Key(rect, face, pushed);
        if (symbol.HasValue)
            ButtonTitle(content, label, size, face == slate ? white : ink, symbol);
        else
        {
            float shine = Mathf.Repeat(age - .48f, 4.4f);
            if (shine < 1 && !pushed)
            {
                var tint = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Sin(Mathf.PI * shine));
                GUI.DrawTextureWithTexCoords(Inset(content, 9), reflection, R(.75f - 2.5f * shine, 0, 2, 1));
                GUI.color = tint;
            }
            var pivot = content.center;
            float pulse = pushed ? 3 : Mathf.Sin(age * 3f) * 3;
            Text(R(content.x + 4, pivot.y - 36, 355, 72), label, size, ink, true, true);
            NavigationIcon(R(content.xMax - 82 + pulse, pivot.y - 30, 60, 60), 3);
        }
        GUI.matrix = resting;
        return clicked;
    }

    private bool HomeTool(Rect rect, HomeIcon icon, string label, float offset)
    {
        var hit = R(rect.x - 13, rect.y, rect.width + 14, rect.height);
        bool click = Press(hit);
        if (Event.current.type != EventType.Repaint)
            return click;
        dock ??= Resources.Load<Texture2D>("Dock");
        bool down = Down(hit);
        bool style = icon == HomeIcon.Style;
        var tile = R(rect.center.x - 108 + offset, rect.y - 11, 216, 216);
        GUI.DrawTextureWithTexCoords(tile, dock, R(style ? 0 : .5f, down ? 0 : .5f, .5f, .5f));
        float y = tile.y + (down ? 7 : 0);
        float side = style ? 126 : 106;
        Badge(R(tile.center.x - side * .5f, y + 85 - side * .5f, side, side), icon);
        Text(R(tile.x + 28, y + 138, 160, 50), label, 25, white, true, true);
        return click;
    }

    private static void Beam(Vector2 from, Vector2 to, float thickness, Color color)
    {
        Matrix4x4 previous = GUI.matrix;
        Vector2 direction = to - from;
        GUI.matrix =
            previous *
            Matrix4x4.TRS(from, Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg),
                          Vector3.one);
        Fill(R(0, -thickness / 2, direction.magnitude, thickness), color);
        GUI.matrix = previous;
    }
}
}
