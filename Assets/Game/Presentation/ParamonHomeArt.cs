using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private readonly Texture2D[,] wardrobe = new Texture2D[6, 3];
    private int homeGenerationIndex = -1;
    private Texture2D moves, crest, dock, instruments, igniter;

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
        if (Press(R(346, 85, 395, 580), playSound: false) && Stage.React())
            PlayGear(visorReply);

        if (HomeTool(R(38, 195, 186, 190), ButtonIcon.Style, L.T("homeart.outfit"),
                     -12 * motionScale * HomeSettle(intro, .055f, .20f)))
            Go(Page.Dress);

        if (homeGenerationIndex >= 0)
            HomePersonality(intro);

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
        if (HomeAction(R(28, 702, 277, 118), L.T("dqn.records"), slate,
                       rise * HomeSettle(intro, .12f, .18f, spring: true), age))
            Go(Page.History);
        if (HomeAction(R(308, 669, 500, 152), L.T("dqn.design"), orange,
                       rise * HomeSettle(intro, .145f, .18f, spring: true), age))
            Go(Page.Learning);
        if (HomeAction(R(812, 683, 360, 137), L.T("dqn.fight"), aqua,
                       rise * HomeSettle(intro, .17f, .18f, spring: true), age))
            Go(Page.BattleMode);
    }

    private void PersonalityIcon(Rect area, int axis)
    {
        if (axis == 5)
            StatIcon(area, 4);
        else
            MoveIcon(area, axis switch {
                0 => 0,
                1 => 1,
                2 => 2,
                3 => 5,
                _ => 10
            });
    }

    private void HomePersonality(float intro)
    {
        int[] scores = player.Generations[homeGenerationIndex].After;
        var card = R(850, 287, 320, 343);
        if (Press(card))
        {
            viewedGeneration = homeGenerationIndex;
            Go(Page.Learning);
            return;
        }

        Panel(card);
        Text(R(861, 297, 298, 56), PersonalityName(scores), 26, aqua, true, true);
        ButtonTitle(Key(R(869, 550, 282, 67), slate, Down(card)), L.T("dqn.generations"), 19, white,
                    ButtonIcon.NextPage);
        if (Event.current.type != EventType.Repaint)
            return;
        var center = new Vector2(1010, 452);
        const float radius = 65;
        float reach = radius * Mathf.SmoothStep(0, 1, (intro - .05f) / .35f);
        for (int i = 0; i < scores.Length; i++)
        {
            int next = (i + 1) % scores.Length;
            Vector2 axis = PersonalityAxis(i);
            Vector2 adjacent = PersonalityAxis(next);
            Beam(center, center + axis * radius, 1, slate);
            Beam(center + axis * radius, center + adjacent * radius, 1, muted);
            Beam(center + axis * (radius * .5f), center + adjacent * (radius * .5f), 1, slate);

            Vector2 value = center + axis * (reach * scores[i] / 100f);
            Vector2 nextValue = center + adjacent * (reach * scores[next] / 100f);
            Beam(value, nextValue, 4, aqua);
            Plate(R(value.x - 3, value.y - 3, 6, 6), aqua, 3);

            var icon = center + axis * 85;
            PersonalityIcon(R(icon.x - 20, icon.y - 20, 40, 40), i);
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

    private bool HomeAction(Rect rect, string label, Color face, float offset, float age)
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
        if (face == slate)
        {
            ButtonTitle(Key(rect, face, pushed), label, 28, white, ButtonIcon.Notebook);
        }
        else if (face == aqua)
        {
            Rect content = Key(rect, face, pushed);
            GUI.DrawTextureWithTexCoords(R(content.x + 18, content.center.y - 49, 100, 100), cup,
                                         R(.75f, 0, .25f, .25f));
            Text(R(content.x + 109, content.center.y - 45, 202, 87), label, 37, ink, true, true);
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
                GUI.DrawTextureWithTexCoords(R(rect.x + 53, rect.y + 15, 388, 86), reflection,
                                             R(.75f - 2.5f * shine, 0, 2, 1));
                GUI.color = tint;
            }
            float y = rect.y + 63 + (pushed ? 9 : 0);
            float pulse = pushed ? 3 : Mathf.Sin(age * 3f) * 3;
            Head(R(rect.x + 43, y - 63, 126, 126), player.Outfit);
            Text(R(rect.x + 158, y - 50, 230, 93), label, 44, ink, true, true);
            NavigationIcon(R(rect.x + 393 + pulse, y - 27, 54, 54), 3);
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
