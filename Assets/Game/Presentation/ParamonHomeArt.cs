using UnityEngine;

namespace Paramon.Presentation
{
    public sealed partial class ParamonGame
    {
        private enum HomeIcon { Style, Notebook, Settings, Players, Battle }

        private Texture2D circle;

        private void Wordmark()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(-5, new Vector2(600, 68));
            const string title = "パラモン";
            const int size = 78;
            Text(R(378, 15, 444, 104), title, size, ink, true, true);
            for (int edge = 0; edge < 8; edge++)
            {
                float angle = edge * Mathf.PI / 4;
                Text(R(378 + Mathf.Cos(angle) * 5, 8 + Mathf.Sin(angle) * 5, 444, 104),
                    title, size, ink, true, true);
            }
            Text(R(378, 11, 444, 104), title, size, mint, true, true);
            Text(R(378, 8, 444, 104), title, size, white, true, true);
            Beam(new Vector2(367, 52), new Vector2(346, 43), 4, ink);
            Beam(new Vector2(362, 69), new Vector2(333, 73), 5, mint);
            Beam(new Vector2(830, 64), new Vector2(848, 54), 4, ink);
            Beam(new Vector2(834, 79), new Vector2(866, 80), 5, mint);
            GUI.matrix = previous;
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
            GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, from);
            Fill(R(from.x, from.y - thickness / 2, direction.magnitude, thickness), color);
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
