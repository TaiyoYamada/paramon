using System.Collections.Generic;
using UnityEngine;

namespace Paramon
{
internal static class SkyFerry
{
    internal static Mesh Build()
    {
        const int hullSides = 24;
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var triangles = new List<int>();
        var ceramic = new Color32(223, 217, 189, 0);
        var iron = new Color32(44, 52, 56, 0);
        var titanium = new Color32(119, 132, 132, 0);
        var vermilion = new Color32(196, 69, 43, 0);
        var seal = new Color32(28, 40, 46, 0);
        var cockpit = new Color32(74, 108, 117, 0);
        var warmGlass = new Color32(250, 199, 111, 108);
        var cabinShadow = new Color32(109, 78, 58, 30);
        var lamp = new Color32(88, 240, 204, 238);
        var hull = new(float along, float offset, float y, float height, float width)[] {
            (-2f, 0, .02f, .12f, .11f),    (-1.91f, 0, .05f, .17f, .18f), (-1.68f, 0, .12f, .25f, .25f),
            (-1.32f, 0, .14f, .41f, .35f), (-.93f, 0, .16f, .59f, .45f),  (-.56f, 0, .17f, .64f, .49f),
            (.35f, 0, .17f, .65f, .51f),   (1.05f, 0, .15f, .60f, .51f),  (1.47f, 0, .10f, .49f, .46f),
            (1.73f, 0, .04f, .36f, .36f),  (1.91f, 0, -.03f, .23f, .23f), (1.98f, 0, -.06f, .13f, .13f),
            (2f, 0, -.06f, .045f, .053f)
        };

        int Vertex(Vector3 point, Color32 paint)
        {
            vertices.Add(point);
            colors.Add(paint);
            return vertices.Count - 1;
        }

        void Triangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        void Quad(int a, int b, int c, int d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        Vector3 Section(float angle, float height, float width, Vector3 across, float clearance = 0)
        {
            float up = Mathf.Cos(angle);
            float side = Mathf.Sin(angle);
            return Vector3.up * (up * (height + clearance)) +
                   across * (side * (width + clearance) * (1 + .16f * Mathf.Min(0, up)));
        }

        // 断面のつなぎ目で明暗が切れないよう、周囲の頂点を隣り合う断面で共有する。
        void Loft(Vector3 origin, Vector3 axis,
                  (float along, float offset, float y, float height, float width)[] sections, int sides,
                  Color32 top, Color32 bottom)
        {
            Vector3 across = Vector3.Cross(axis, Vector3.up);
            int first = vertices.Count;
            for (int ring = 0; ring < sections.Length; ring++)
            {
                var section = sections[ring];
                Vector3 center =
                    origin + axis * section.along + across * section.offset + Vector3.up * section.y;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * (2 * Mathf.PI / sides);
                    float upper = Mathf.InverseLerp(-.39f, -.04f, Mathf.Cos(angle));
                    int vertex = Vertex(center + Section(angle, section.height, section.width, across),
                                        Color32.Lerp(bottom, top, upper));
                    int next = first + ring * sides + (side + 1) % sides;
                    if (ring > 0)
                        Quad(vertex - sides, next - sides, next, vertex);
                }
            }
            for (int end = 0; end <= 1; end++)
            {
                int ring = end * (sections.Length - 1);
                var section = sections[ring];
                Vector3 center =
                    origin + axis * section.along + across * section.offset + Vector3.up * section.y;
                int cap = Vertex(center, top);
                int edge = first + ring * sides;
                for (int side = 0; side < sides; side++)
                {
                    int next = edge + (side + 1) % sides;
                    if (end == 0)
                        Triangle(cap, next, edge + side);
                    else
                        Triangle(cap, edge + side, next);
                }
            }
        }

        Vector3 Skin(float x, float angle, float clearance)
        {
            int i = 1;
            while (hull[i].along < x)
                i++;
            var a = hull[i - 1];
            var b = hull[i];
            float t = Mathf.InverseLerp(a.along, b.along, x);
            return new Vector3(x, Mathf.Lerp(a.y, b.y, t), 0) +
                   Section(angle, Mathf.Lerp(a.height, b.height, t), Mathf.Lerp(a.width, b.width, t),
                           Vector3.forward, clearance);
        }

        void Panel(float start, float end, float lowerStart, float lowerEnd, float top, float bottom,
                   float clearance, Color32 upperPaint, Color32 lowerPaint)
        {
            int length = Mathf.CeilToInt((end - start) / .16f);
            int rows = Mathf.CeilToInt(Mathf.Abs(bottom - top) / 12f);
            int first = vertices.Count;
            for (int row = 0; row <= rows; row++)
            {
                float t = (float)row / rows;
                float left = Mathf.Lerp(start, lowerStart, t);
                float right = Mathf.Lerp(end, lowerEnd, t);
                float angle = Mathf.Lerp(top, bottom, t) * Mathf.Deg2Rad;
                for (int column = 0; column <= length; column++)
                {
                    int vertex =
                        Vertex(Skin(Mathf.Lerp(left, right, (float)column / length), angle, clearance),
                               Color32.Lerp(upperPaint, lowerPaint, t));
                    if (row == 0 || column == 0)
                        continue;
                    int above = first + (row - 1) * (length + 1) + column;
                    if (bottom > top)
                        Quad(above - 1, vertex - 1, vertex, above);
                    else
                        Quad(above - 1, above, vertex, vertex - 1);
                }
            }
        }

        void Lathe(Vector3 center, (float radius, float height, Color32 paint)[] profile)
        {
            const int sides = 18;
            int first = vertices.Count;
            for (int ring = 0; ring < profile.Length; ring++)
            {
                var section = profile[ring];
                int following = (ring + 1) % profile.Length;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * (2 * Mathf.PI / sides);
                    int vertex =
                        Vertex(center + new Vector3(Mathf.Cos(angle) * section.radius, section.height,
                                                    Mathf.Sin(angle) * section.radius),
                               section.paint);
                    int next = (side + 1) % sides;
                    Quad(vertex, first + ring * sides + next, first + following * sides + next,
                         first + following * sides + side);
                }
            }
        }

        Loft(Vector3.zero, Vector3.right, hull, hullSides, ceramic, iron);

        Loft(Vector3.zero, Vector3.forward,
             new[] { (-1.22f, 1.08f, -.05f, .020f, .065f), (-1.13f, 1.06f, -.09f, .045f, .17f),
                     (-.82f, .96f, -.16f, .083f, .31f), (-.57f, .79f, -.15f, .098f, .40f),
                     (0f, .56f, -.10f, .135f, .64f), (.57f, .79f, -.15f, .098f, .40f),
                     (.82f, .96f, -.16f, .083f, .31f), (1.13f, 1.06f, -.09f, .045f, .17f),
                     (1.22f, 1.08f, -.05f, .020f, .065f) },
             14, titanium, iron);
        Loft(Vector3.zero, Vector3.forward,
             new[] { (-.82f, 1.76f, .45f, .024f, .072f), (-.71f, 1.70f, .39f, .049f, .15f),
                     (-.37f, 1.56f, .25f, .076f, .24f), (0f, 1.50f, .15f, .091f, .28f),
                     (.37f, 1.56f, .25f, .076f, .24f), (.71f, 1.70f, .39f, .049f, .15f),
                     (.82f, 1.76f, .45f, .024f, .072f) },
             12, vermilion, iron);

        Panel(1.57f, 1.88f, 1.57f, 1.88f, -44, 44, .014f, seal, seal);
        Panel(1.61f, 1.85f, 1.61f, 1.85f, -39, 39, .023f, cockpit, cockpit);
        for (int side = -1; side <= 1; side += 2)
        {
            Panel(1.16f, 1.83f, 1.09f, 1.67f, side * 43, side * 92, .015f, seal, seal);
            Panel(1.22f, 1.78f, 1.18f, 1.65f, side * 49, side * 86, .024f, cockpit, seal);
            Panel(-1.07f, 1.08f, -.98f, 1.13f, side * 60, side * 97, .011f, seal, seal);
            for (int i = 0; i < 5; i++)
            {
                float x = -.88f + .38f * i;
                Panel(x, x + .27f, x + .043f, x + .30f, side * 65, side * 90, .019f, cabinShadow, warmGlass);
            }
            Panel(-1.47f, .98f, -1.35f, 1.14f, side * 100, side * 111, .011f, vermilion, vermilion);
            Panel(-1.998f, -1.83f, -1.998f, -1.86f, side * 71, side * 106, .016f, lamp, lamp);

            var center = new Vector3(-.27f, -.10f, side * .84f);
            // ダクトの縁を返して空洞を作り、下から羽根と内壁が見えるようにする。
            Lathe(center, new[] { (.254f, .16f, iron), (.281f, .195f, titanium), (.336f, .18f, ceramic),
                                  (.377f, .11f, ceramic), (.386f, -.03f, vermilion), (.373f, -.18f, iron),
                                  (.337f, -.29f, titanium), (.288f, -.28f, titanium), (.253f, -.21f, iron) });
            Lathe(center,
                  new[] { (.005f, .075f, titanium), (.070f, .063f, titanium), (.101f, -.016f, iron),
                          (.092f, -.131f, iron), (.049f, -.179f, titanium), (.005f, -.193f, titanium) });
            for (int blade = 0; blade < 5; blade++)
            {
                float angle = blade * (2 * Mathf.PI / 5);
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Loft(center, radial,
                     new[] { (.067f, .010f, -.043f, .012f, .023f), (.127f, .012f, -.073f, .018f, .044f),
                             (.195f, -.012f, -.079f, .015f, .041f), (.243f, -.053f, -.064f, .011f, .022f) },
                     8, iron, titanium);
            }
        }

        var mesh = new Mesh { name = "Sky ferry" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
}
