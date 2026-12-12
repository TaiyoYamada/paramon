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
    private Texture2D moves;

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
        GUI.DrawTextureWithTexCoords(rect, moves, R(tile % 3 / 3f, (2 - tile / 3) / 3f, 1f / 3, 1f / 3));
    }

    private void Home()
    {
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(R(28, 1, 423, 141), wordmark, ScaleMode.ScaleToFit);
        if (Press(R(412, 125, 370, 556)))
            Stage.React();

        if (HomeTool(R(48, 244, 161, 145), HomeIcon.Style, "きせかえ"))
            Go(Page.Dress);
        if (HomeTool(R(48, 431, 161, 145), HomeIcon.Notebook, "［対戦成績{たいせんせいせき}］"))
            Go(Page.History);

        Rect sound = R(1086, 28, 84, 76);
        if (Press(sound))
        {
            meter.mute = !meter.mute;
            if (!capture)
                PlayerPrefs.SetInt("Paramon.Muted", meter.mute ? 1 : 0);
        }
        var speaker = Key(sound, slate, Down(sound), false).center;
        Plate(R(speaker.x - 20, speaker.y - 8, 12, 16), white, 3);
        for (int i = 0; i < 6; i++)
            Plate(R(speaker.x - 12 + i * 2, speaker.y - 8 - i * 1.8f, 4, 16 + i * 3.6f), white, 1);
        if (meter.mute)
        {
            Beam(speaker + new Vector2(7, 7), speaker + new Vector2(21, -7), 5, coral);
            Beam(speaker + new Vector2(7, -7), speaker + new Vector2(21, 7), 5, coral);
        }
        else
        {
            for (int n = 0; n < 2; n++)
                for (int k = -4; k < 4; k++)
                {
                    Vector2 Arc(int step) =>
                        speaker + new Vector2(Mathf.Cos(step * .18f), Mathf.Sin(step * .18f)) * (10 + n * 9);
                    Beam(Arc(k), Arc(k + 1), 4, white);
                }
        }

        if (Button(R(28, 714, 329, 102), "みんなでバトル", null, 25, symbol: HomeIcon.Players))
            OpenMultiplayer();
        if (Button(R(372, 714, 338, 102), "パラメータ［調整{ちょうせい}］", white, 26,
                   symbol: HomeIcon.Settings))
            Go(Page.Settings);
        var start = R(725, 690, 447, 126);
        bool clicked = Press(start, true);
        var inside = Key(start, new Color32(255, 184, 45, 255), Down(start), true);
        float shine = Mathf.Repeat(Time.unscaledTime, 4.4f);
        if (shine < 1 && !Down(start))
        {
            var streak = new Color(1, 1, .91f, .23f * Mathf.Sin(Mathf.PI * shine));
            var x = inside.x + 34 + shine * (inside.width - 128);
            Beam(new Vector2(x, inside.yMax - 5), new Vector2(x + 56, inside.y + 5), 25, streak);
            Beam(new Vector2(x + 22, inside.yMax - 5), new Vector2(x + 78, inside.y + 5), 7, streak);
        }
        var pivot = inside.center;
        float pulse = Mathf.Sin(Time.unscaledTime * 3f) * 3;
        Text(R(inside.x + 4, pivot.y - 36, 355, 72), "ひとりでバトル", 40, ink, true, true);
        for (int k = 0; k < 2; k++)
        {
            var v = new Vector2(inside.xMax - 62 + k * 23 + pulse, pivot.y);
            Beam(v + new Vector2(-8, -19), v + new Vector2(7, 3), 11, ink);
            Beam(v + new Vector2(-8, 19), v + new Vector2(7, -3), 11, ink);
        }
        if (clicked)
            Go(Page.Enemies);
    }

    private bool HomeTool(Rect rect, HomeIcon icon, string label)
    {
        bool click = Press(rect);
        float drop = Down(rect) ? 6 : 0;
        var backing = R(rect.x + 20, rect.y + 13, rect.width - 40, 108);
        Key(backing, slate, Down(rect), false);
        Badge(R(rect.x + 20, rect.y - 14 + drop, 121, 121), icon);
        var tab = R(rect.x, rect.y + 92 + drop, rect.width, 57);
        Plate(tab, ink, 17);
        Text(tab, label, 24, white, true, true);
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
