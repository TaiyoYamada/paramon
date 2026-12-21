using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private readonly Texture2D[,] wardrobe = new Texture2D[6, 3];
    private int homeGenerationIndex = -1;
    private Texture2D moves, balloon, crest, dock, instruments, igniter;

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
        moves ??= Resources.Load<Texture2D>("Moves");
        GUI.DrawTextureWithTexCoords(rect, moves, R(tile % 4 / 4f, (2 - tile / 4) / 3f, 1f / 4, 1f / 3));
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
        if (Press(R(346, 85, 395, 602), playSound: false) && Stage.React())
            PlayGear(visorReply);

        Rect prompt = R(827, 121, 343, 111);
        bool openSettings = Press(prompt);
        if (Event.current.type == EventType.Repaint)
        {
            balloon ??= Resources.Load<Texture2D>("Balloon");
            bool editing = Down(prompt);
            Stage.LookAtPrompt(editing);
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
            GUI.DrawTexture(R(prompt.x - 33, prompt.y + press - 33, prompt.width + 66, prompt.height + 66),
                            balloon);
            Text(R(prompt.x + 42, prompt.y + 6 + press, 286, 41), L.T("rl.ask"), 22, ink, true, true);
            Text(R(prompt.x + 42, prompt.y + 45 + press, 161, 53),
                 (player.Settings.HasBrain || player.Settings.Trained) ? L.T("rl.ready") : L.T("rl.initial"),
                 22, ink, true, true);
            Rect edit = Key(R(prompt.x + 207, prompt.y + 49 + press, 104, 48), gold, editing);
            Text(edit, L.T("homeart.edit"), 20, ink, true, true);
            GUI.matrix = resting;
        }
        if (openSettings)
            Go(Page.Learning);

        if (HomeTool(R(38, 195, 186, 190), ButtonIcon.Style, L.T("homeart.outfit"),
                     -12 * motionScale * HomeSettle(intro, .055f, .20f)))
            Go(Page.Dress);

        if (homeGenerationIndex >= 0)
            HomePersonality();

        var options = R(878, 28, 190, 76);
        if (Button(options, L.T("options.title"), slate, 26))
            Go(Page.Options);
        Rect sound = R(1086, 28, 84, 76);
        if (Press(sound, playSound: false))
        {
            if (meter.mute)
                SetLevels(effectLevel, musicLevel);
            else
                SetLevels(0, 0);
        }
        var speaker = Key(sound, slate, Down(sound)).center;
        NavigationIcon(R(speaker.x - 26, speaker.y - 26, 52, 52), meter.mute ? 1 : 0);

        float rise = 14 * motionScale;
        if (HomeAction(R(28, 714, 329, 102), L.T("dqn.records"), slate, 27, ButtonIcon.Notebook,
                       rise * HomeSettle(intro, .12f, .18f, spring: true), age))
            Go(Page.History);
        if (HomeAction(R(372, 714, 338, 102), L.T("dqn.design"), white, 29, ButtonIcon.Settings,
                       rise * HomeSettle(intro, .145f, .18f, spring: true), age))
            Go(Page.Learning);
        if (HomeAction(R(724, 697, 448, 119), L.T("dqn.fight"), orange, 36, null,
                       rise * HomeSettle(intro, .17f, .18f, spring: true), age))
            Go(Page.Enemies);
    }

    private void HomePersonality()
    {
        int[] scores = player.Generations[homeGenerationIndex].After;
        var card = R(810, 264, 360, 393);
        if (Press(card))
        {
            generationIndex = homeGenerationIndex;
            comparing = true;
            Go(Page.Learning);
            return;
        }

        Panel(card);
        Text(R(824, 275, 332, 54), PersonalityName(scores), 25, aqua, true, true);
        Text(R(824, 609, 332, 31), L.F("dqn.generation", homeGenerationIndex + 1), 18, muted, true, true);
        if (Event.current.type != EventType.Repaint)
            return;
        var center = new Vector2(990, 470);
        const float radius = 88;
        for (int i = 0; i < scores.Length; i++)
        {
            int next = (i + 1) % scores.Length;
            Vector2 axis = PersonalityAxis(i);
            Vector2 adjacent = PersonalityAxis(next);
            Beam(center, center + axis * radius, 1, slate);
            Beam(center + axis * radius, center + adjacent * radius, 1, muted);
            Beam(center + axis * (radius * .5f), center + adjacent * (radius * .5f), 1, slate);

            Vector2 value = center + axis * (radius * scores[i] / 100f);
            Vector2 nextValue = center + adjacent * (radius * scores[next] / 100f);
            Beam(value, nextValue, 3, aqua);
            Plate(R(value.x - 3, value.y - 3, 6, 6), aqua, 3);

            float y = center.y + axis.y * 110;
            float x = center.x + axis.x * 136;
            Text(R(x - 68, y - 24, 136, 27), L.T($"dqn.axis{i}"), 15, white, true, true);
            Text(R(x - 68, y + 4, 136, 25), scores[i].ToString(), 17, aqua, true, true);
        }

        Vector2 PersonalityAxis(int index)
        {
            float angle = index * (2 * Mathf.PI / scores.Length);
            return new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
        }
    }

    private static float HomeSettle(float age, float delay, float duration, bool spring = false)
    {
        float phase = Mathf.Clamp01((age - delay) / duration);
        float remaining = 1 - phase;
        float bounce = spring ? 1.25f * Mathf.Sin(phase * Mathf.PI) : 0;
        return remaining * remaining * (remaining - bounce);
    }

    private bool HomeAction(Rect rect, string label, Color face, int size, ButtonIcon? symbol, float offset,
                            float age)
    {
        // 表示位置から押し始めても、止まるまで同じ範囲で指を離せるようにする。
        var hit = R(rect.x, rect.y - 4, rect.width, rect.height + 18);
        bool clicked = Press(hit, face != slate);
        if (Event.current.type != EventType.Repaint)
            return clicked;

        // 入力判定を動かさず、見た目だけを動かす。
        bool pushed = Down(hit);
        var resting = GUI.matrix;
        GUI.matrix *= Matrix4x4.Translate(Vector3.up * offset);
        if (symbol.HasValue)
        {
            Rect content = Key(rect, face, pushed);
            ButtonTitle(content, label, size, face == slate ? white : ink, symbol);
        }
        else
        {
            igniter ??= Resources.Load<Texture2D>("Igniter");
            GUI.DrawTextureWithTexCoords(rect, igniter, R(pushed ? .5f : 0, 0, .5f, 1));
            float shine = Mathf.Repeat(age - .48f, 4.4f);
            if (shine < 1 && !pushed)
            {
                var tint = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Sin(Mathf.PI * shine));
                GUI.DrawTextureWithTexCoords(R(rect.x + 53, rect.y + 12, 342, 68), reflection,
                                             R(.75f - 2.5f * shine, 0, 2, 1));
                GUI.color = tint;
            }
            float y = rect.y + 49 + (pushed ? 8 : 0);
            float pulse = pushed ? 3 : Mathf.Sin(age * 3f) * 3;
            Text(R(rect.x + 40, y - 36, 304, 72), label, size, ink, true, true);
            NavigationIcon(R(rect.x + 344 + pulse, y - 26, 52, 52), 3);
        }
        GUI.matrix = resting;
        return clicked;
    }

    private bool HomeTool(Rect rect, ButtonIcon icon, string label, float offset)
    {
        var hit = R(rect.x - 13, rect.y, rect.width + 14, rect.height);
        bool click = Press(hit);
        if (Event.current.type != EventType.Repaint)
            return click;
        dock ??= Resources.Load<Texture2D>("Dock");
        bool down = Down(hit);
        bool style = icon == ButtonIcon.Style;
        var tile = R(rect.center.x - 101 + offset, rect.y - 6, 202, 202);
        GUI.DrawTextureWithTexCoords(tile, dock, R(style ? 0 : .5f, down ? 0 : .5f, .5f, .5f));
        float y = tile.y + (down ? 7 : 0);
        instruments ??= Resources.Load<Texture2D>("Instruments");
        float side = style ? 138 : 128;
        Rect item = R(tile.center.x - side * .5f, y + 70 - side * .5f, side, side);
        Rect uv = R(style ? 0 : .5f, 0, .5f, 1);
        var tint = GUI.color;
        GUI.color = new Color(.02f, .04f, .075f, .48f);
        GUI.DrawTextureWithTexCoords(R(item.x, item.y + (down ? 2 : 6), side, side), instruments, uv);
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(item, instruments, uv);
        Text(R(tile.x + 31, y + 129, 140, 45), label, L.English ? 22 : 24, white, true, true);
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
