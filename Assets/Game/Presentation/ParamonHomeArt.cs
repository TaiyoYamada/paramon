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
        Players,
        Battle
    }

    private Texture2D circle;

    private void Wordmark()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Chamfer(R(28, 25, 498, 111), ink, 17);
        Beam(new Vector2(39, 109), new Vector2(54, 53), 8, mint);
        Text(R(70, 27, 440, 101), "PARAMON", 66, white, false, true);
        Beam(new Vector2(471, 108), new Vector2(498, 53), 8, mint);
    }

    private static void Chamfer(Rect rect, Color color, int corner)
    {
        Fill(R(rect.x, rect.y + corner, rect.width, rect.height - corner * 2), color);
        for (int row = 0; row < corner; row++)
        {
            int offset = corner - row;
            Fill(R(rect.x + offset, rect.y + row, rect.width - offset, 1), color);
            Fill(R(rect.x, rect.yMax - 1 - row, rect.width - offset, 1), color);
        }
    }

    private void DrawIcon(Rect rect, HomeIcon icon, Color color)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Vector2 uv(float x, float y) => new Vector2(rect.x + x * rect.width, rect.y + y * rect.height);
        void stroke(float x, float y, float endX, float endY, float thickness = .10f) =>
            Beam(uv(x, y), uv(endX, endY), thickness * rect.width, color);
        void dot(float x, float y, float radius) => Dot(uv(x, y), radius * rect.width, color);

        switch (icon)
        {
        case HomeIcon.Style:
            stroke(.16f, .78f, .71f, .27f, .17f);
            stroke(.28f, .88f, .20f, .45f);
            stroke(.63f, .10f, .63f, .36f);
            stroke(.50f, .23f, .76f, .23f);
            dot(.87f, .54f, .075f);
            dot(.33f, .25f, .075f);
            break;
        case HomeIcon.Notebook:
            stroke(.15f, .16f, .15f, .87f);
            stroke(.15f, .84f, .90f, .84f);
            stroke(.36f, .69f, .36f, .49f, .12f);
            stroke(.57f, .69f, .57f, .32f, .12f);
            stroke(.78f, .69f, .78f, .16f, .12f);
            break;
        case HomeIcon.Settings:
            stroke(.08f, .23f, .92f, .23f);
            stroke(.08f, .50f, .92f, .50f);
            stroke(.08f, .77f, .92f, .77f);
            dot(.37f, .23f, .12f);
            dot(.69f, .50f, .12f);
            dot(.27f, .77f, .12f);
            break;
        case HomeIcon.Players:
            dot(.32f, .30f, .18f);
            dot(.75f, .37f, .14f);
            dot(.32f, .74f, .25f);
            dot(.76f, .75f, .19f);
            break;
        case HomeIcon.Battle:
            stroke(.58f, .07f, .28f, .53f, .20f);
            stroke(.31f, .51f, .69f, .47f, .16f);
            stroke(.67f, .48f, .38f, .93f, .20f);
            break;
        }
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

    private void Dot(Vector2 center, float radius, Color color)
    {
        if (!circle)
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            var origin = Vector2.one * (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(origin, new Vector2(x, y));
                    byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(size / 2f - distance));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            circle = new Texture2D(size, size, TextureFormat.RGBA32, false);
            circle.SetPixels32(pixels);
            circle.Apply(false, true);
        }

        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(R(center.x - radius, center.y - radius, radius * 2, radius * 2), circle);
        GUI.color = previous;
    }
}
}
