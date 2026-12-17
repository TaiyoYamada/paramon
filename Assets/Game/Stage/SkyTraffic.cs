using System.Collections.Generic;
using UnityEngine;

namespace Paramon
{
// 遠景と手すりの間を行き交う物体を、会場ごとに1枚のメッシュへまとめる。
internal sealed class SkyTraffic
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> triangles = new List<int>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Vector2> motion = new List<Vector2>();
    static readonly Color32 Ivory = new Color32(246, 234, 203, 0);
    static readonly Color32 Ink = new Color32(40, 60, 89, 0);
    static readonly Color32 Gold = new Color32(238, 150, 53, 0);
    static readonly Color32 Ice = new Color32(128, 247, 253, 240);
    static readonly Color32 Pearl = new Color32(252, 250, 191, 232);
    static readonly Color32 Bronze = new Color32(151, 98, 61, 0);
    Matrix4x4 pose;
    Vector2 wave;

    public static Mesh Build(int venue)
    {
        var builder = new SkyTraffic();
        int count = venue == 2 ? 15 : 10;
        for (int i = 0; i < count; i++)
        {
            float phase = i * 2.4f;
            float yaw = 360f * i / count + (venue == 1 ? -2 : venue == 0 ? -4 : 4) + 5 * Mathf.Sin(phase);
            float scale = (i % 3 == 0 ? .85f : .60f) + .08f * Mathf.Cos(phase);
            float height = venue == 0 ? 1.97f : 1.52f;
            Vector3 center = Quaternion.Euler(0, yaw, 0) *
                             new Vector3(0, height + .83f * Mathf.Sin(phase), 41 + 7 * Mathf.Cos(phase));
            float tilt = venue == 1 ? 22 * Mathf.Cos(phase) : 3 * Mathf.Cos(phase);
            builder.pose = Matrix4x4.TRS(center, Quaternion.Euler(0, yaw + 16 * Mathf.Sin(phase), tilt),
                                         Vector3.one * scale);
            builder.wave = new Vector2(phase, venue == 2 ? .64f : .18f);
            if (venue == 0)
                builder.Airship();
            else if (venue == 1)
                builder.Satellite();
            else
                builder.Lantern();
        }
        var mesh = new Mesh { name = "Sky traffic" };
        mesh.SetVertices(builder.vertices);
        mesh.SetColors(builder.colors);
        mesh.SetUVs(0, builder.motion);
        mesh.SetTriangles(builder.triangles, 0);
        mesh.SetNormals(builder.normals);
        mesh.UploadMeshData(true);
        return mesh;
    }

    void Vertex(Vector3 p, Color32 color)
    {
        vertices.Add(pose.MultiplyPoint3x4(p));
        colors.Add(color);
        motion.Add(wave);
    }

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color)
    {
        int start = vertices.Count;
        Vertex(a, color);
        Vertex(b, color);
        Vertex(c, color);
        Vertex(d, color);
        Vector3 normal = pose.MultiplyVector(Vector3.Cross(c - a, d - b)).normalized;
        for (int i = 0; i < 4; i++)
            normals.Add(normal);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
        triangles.Add(start);
        triangles.Add(start + 2);
        triangles.Add(start + 3);
    }

    // 断面をつなぎ、曲面に沿って塗り分ける。軸方向に開いた端は半径を0にする。
    void Drum(Vector3 center, Vector3 axis, float from, float to, float r0, float r1, Color32 color,
              int sides = 10)
    {
        Vector3 u = Vector3.Cross(axis, Vector3.forward);
        Vector3 v = Vector3.Cross(axis, u);
        Vector3 a = center + axis * from, b = center + axis * to;
        Vector3 p = u;
        for (int i = 1; i <= sides; i++)
        {
            float angle = i * 2 * Mathf.PI / sides;
            Vector3 q = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            Quad(a + p * r0, a + q * r0, b + q * r1, b + p * r1, color);
            // 船体の丸い断面は隣接する面と法線をそろえ、金属の細い反射をつなぐ。
            if (sides >= 10)
            {
                Vector3 np = pose.MultiplyVector(p * (to - from) + axis * (r0 - r1)).normalized;
                Vector3 nq = pose.MultiplyVector(q * (to - from) + axis * (r0 - r1)).normalized;
                int end = normals.Count;
                normals[end - 4] = normals[end - 1] = np;
                normals[end - 3] = normals[end - 2] = nq;
            }
            p = q;
        }
    }

    // シルエットが横長の巡航艇。外皮の継ぎ目、窓と尾翼は輪郭を保てる大きさにする。
    void Airship()
    {
        void Hull(float a, float b, float r0, float r1, Color32 color) =>
            Drum(Vector3.zero, Vector3.right, a, b, r0, r1, color, 12);
        Hull(-3, -2, .04f, .64f, Gold);
        Hull(-2, -1.82f, .64f, .7f, Ink);
        Hull(-1.82f, -.9f, .7f, .94f, Ivory);
        Hull(-.9f, -.7f, .94f, .97f, Gold);
        Hull(-.7f, -.16f, .97f, 1, Ivory);
        Hull(-.16f, -.08f, 1, 1, Bronze);
        Hull(-.08f, .83f, 1, 1, Ivory);
        Hull(.83f, 1.1f, 1, .95f, Gold);
        Hull(1.1f, 1.75f, .95f, .75f, Ivory);
        Hull(1.75f, 2.2f, .75f, .4f, Ink);
        Hull(2.2f, 2.36f, .4f, 0, Ice);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float fin = sign * 1.24f;
            Quad(new Vector3(-2.8f, 0, 0), new Vector3(-3.27f, fin, 0), new Vector3(-2.65f, fin, 0),
                 new Vector3(-1.28f, 0, 0), Gold);
            Quad(new Vector3(-2.91f, 0, 0), new Vector3(-3.35f, 0, fin), new Vector3(-2.64f, 0, fin),
                 new Vector3(-1.27f, 0, 0), Ink);
        }
        // 客室の前後にある吊り金具が船腹とゴンドラをつなぐ。
        for (int i = -1; i <= 1; i += 2)
            Drum(new Vector3(i * .83f, -.93f, -.28f), Vector3.up, -.05f, .25f, .057f, .057f, Bronze, 5);
        Vector3 cabin = new Vector3(.12f, -1, 0);
        Drum(cabin, Vector3.right, -1.32f, 1.21f, .28f, .31f, Ink, 6);
        Drum(cabin, Vector3.right, 1.21f, 1.51f, .31f, 0, Gold, 6);
        for (int j = 0; j < 6; j++)
        {
            float x = -1.06f + .38f * j;
            Quad(new Vector3(x, -.98f, -.32f), new Vector3(x + .21f, -.98f, -.32f),
                 new Vector3(x + .21f, -1.12f, -.32f), new Vector3(x, -1.12f, -.32f), Ice);
        }
    }

    void Satellite()
    {
        Vector3 hub = Vector3.zero;
        Drum(hub, Vector3.up, -1, -.56f, 0, .62f, Bronze);
        Drum(hub, Vector3.up, -.56f, -.35f, .62f, .65f, Ice);
        Drum(hub, Vector3.up, -.35f, -.25f, .65f, .67f, Ink);
        Drum(hub, Vector3.up, -.25f, .37f, .67f, .67f, Gold);
        Drum(hub, Vector3.up, .37f, .48f, .67f, .65f, Ink);
        // 正面に、縁のある観測レンズを置く。
        var poseBefore = pose;
        pose *= Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0));
        Drum(hub, Vector3.up, .59f, .8f, .28f, .31f, Ink);
        Drum(hub, Vector3.up, .8f, .86f, .25f, 0, Ice);
        pose = poseBefore;
        Drum(hub, Vector3.up, .48f, .9f, .65f, 0, Ivory);
        Drum(hub, Vector3.up, .75f, 1.38f, .07f, .07f, Gold, 5);
        Drum(hub, Vector3.up, 1.38f, 1.6f, .17f, 0, Pearl, 5);
        Drum(hub, Vector3.right, -3.42f, 3.42f, .052f, .052f, Bronze, 6);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector3 Tap(float x, float y, float z) => new Vector3(x * sign, y, z + y * .22f);
            Quad(Tap(.97f, -.66f, 0), Tap(3.62f, -.66f, 0), Tap(3.62f, .66f, 0), Tap(.97f, .66f, 0),
                 new Color32(159, 167, 203, 0));
            for (int j = 0; j < 5; j++)
            {
                float x = 1.03f + j * .51f;
                Color32 cell = j % 2 == 0 ? new Color32(68, 99, 179, 32) : new Color32(43, 64, 131, 32);
                Quad(Tap(x, -.59f, -.04f), Tap(x + .457f, -.59f, -.04f), Tap(x + .457f, .59f, -.04f),
                     Tap(x, .59f, -.04f), cell);
            }
        }
    }

    void Lantern()
    {
        Vector3 up = Vector3.up;
        Vector3 center = Vector3.zero;
        Drum(center, up, -.34f, .28f, .34f, .52f, Ice, 8);
        Drum(center, up, .28f, .89f, .52f, 0, Pearl, 8);
        Drum(center, up, -.74f, -.34f, .16f, .48f, Gold, 8);
        Drum(center, up, -1.21f, -.74f, 0, .16f, Ice, 6);
        // 花灯の明るい芯から小さな光の種が舞い上がる。
        float phase = wave.x;
        for (int i = 0; i < 5; i++)
        {
            float angle = phase + i * 2.39f;
            var seed = new Vector3(Mathf.Cos(angle) * 1.03f, .74f + i * .38f, Mathf.Sin(angle));
            wave = new Vector2(angle, .48f);
            Drum(seed, up, -.13f, 0, 0, .085f, Pearl, 4);
            Drum(seed, up, 0, .13f, .085f, 0, Pearl, 4);
        }
        wave = new Vector2(phase, .64f);
        for (int j = 0; j < 7; j++)
        {
            Quaternion radial = Quaternion.Euler(0, j * 360f / 7, 0);
            Vector3 basePoint = radial * new Vector3(0, -.52f, .31f);
            Vector3 tip = radial * new Vector3(0, .57f, 1.15f);
            Vector3 crest = radial * new Vector3(0, -.12f, .96f);
            Vector3 side = radial * new Vector3(.32f, -.06f, .78f);
            Quad(basePoint, side, tip, crest, new Color32(64, 214, 210, 55));
            Quad(basePoint, crest, tip, radial * new Vector3(-.32f, -.06f, .78f),
                 new Color32(45, 153, 184, 32));
        }
    }
}
}
