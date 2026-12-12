using System.Collections.Generic;
using UnityEngine;

namespace Paramon
{
internal sealed class Landscape
{
    readonly Material ground;
    readonly Material sky;
    readonly Material meadow;
    readonly GameObject edge;
    readonly Texture2D launchBay;
    bool indoor;
    readonly Mesh border;
    readonly Texture2D noise;
    int location = -1;
    static readonly string[] Views = { "Grassland", "Ruins", "Falls" };
    static readonly float[] HorizonCenters = { .39f, .53f, .62f };
    static readonly Color[] Soil = { new Color32(174, 143, 101, 255), new Color32(117, 94, 67, 255),
                                     new Color32(138, 135, 119, 255) };
    static readonly Color[] Grass = { new Color32(124, 138, 57, 255), new Color32(81, 111, 49, 255),
                                      new Color32(105, 122, 79, 255) };

    public Landscape(Transform root)
    {
        sky = new Material(Resources.Load<Shader>("Backdrop"));
        RenderSettings.skybox = sky;
        ground = new Material(Resources.Load<Shader>("Enamel"));
        noise = new Texture2D(256, 256, TextureFormat.RGBA32, true);
        var random = new System.Random(972);
        var pixels = new Color32[256 * 256];
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float value = 0;
                for (int scale = 4; scale <= 128; scale *= 2)
                {
                    float u = x / 256f, v = y / 256f;
                    float left = Mathf.Lerp(Mathf.PerlinNoise(u * scale, v * scale),
                                            Mathf.PerlinNoise((u - 1) * scale, v * scale), u);
                    float right = Mathf.Lerp(Mathf.PerlinNoise(u * scale, (v - 1) * scale),
                                             Mathf.PerlinNoise((u - 1) * scale, (v - 1) * scale), u);
                    value += Mathf.Lerp(left, right, v);
                }
                byte n = (byte)Mathf.Clamp(126 + (value - 3) * 134 + (random.Next(80) - 40), 0, 255);
                pixels[y * 256 + x] = new Color32(n, n, n, 255);
            }
        noise.SetPixels32(pixels);
        noise.Apply(true, true);
        noise.anisoLevel = 4;
        ground.SetTexture("_Noise", noise);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.Destroy(floor.GetComponent<Collider>());
        floor.transform.SetParent(root, false);
        floor.transform.localScale = Vector3.one * 3.6f;
        floor.GetComponent<Renderer>().sharedMaterial = ground;
        launchBay = Resources.Load<Texture2D>("LaunchBay");
        ground.SetTexture("_LaunchBay", launchBay);
        edge = new GameObject("Meadow");
        edge.transform.SetParent(root, false);
        border = edge.AddComponent<MeshFilter>().mesh;
        border.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        meadow = new Material(Resources.Load<Shader>("Wild"));
        edge.AddComponent<MeshRenderer>().sharedMaterial = meadow;
    }

    public void Select(int index, bool inBay)
    {
        if (indoor != inBay)
        {
            indoor = inBay;
            edge.SetActive(!indoor);
            sky.SetFloat("_Indoor", indoor ? 1 : 0);
            ground.SetFloat("_Indoor", indoor ? 1 : 0);
            sky.mainTexture = indoor ? launchBay : Resources.Load<Texture2D>(Views[index]);
        }
        if (indoor || location == index)
            return;
        location = index;
        sky.mainTexture = Resources.Load<Texture2D>(Views[index]);
        sky.SetFloat("_HorizonCenter", HorizonCenters[index]);
        ground.SetColor("_Color", Soil[index]);
        ground.SetColor("_Grass", Grass[index]);
        var random = new System.Random(111 + index);
        float Sample() => (float)random.NextDouble();
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var triangles = new List<int>();
        void Triangle(Vector3 a, Vector3 b, Vector3 c, Color bottom, Color top)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            colors.Add(bottom);
            colors.Add(bottom);
            colors.Add(top);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }
        for (int patch = 0; patch < 4650; patch++)
        {
            float angle = Sample() * Mathf.PI * 2;
            float radius = patch < 4200 ? 3 + Sample() * 14 : 2.8f + Sample() * 3.8f;
            var center = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius;
            float clearing = Mathf.SmoothStep(.10f, 1, (radius - 3) / 4.8f);
            float height = clearing * (.12f + Sample() * .47f);
            var color = Color.Lerp(Grass[index], new Color(1, .82f, .34f), Mathf.Pow(Sample(), 4) * .7f);
            for (int blade = 0; blade < 7; blade++)
            {
                var basePoint = center + new Vector3(Sample() - .5f, 0, Sample() - .5f) * .7f;
                var width = new Vector3(Sample() - .5f, 0, Sample() - .5f) * height * .34f;
                var tip = basePoint + new Vector3(Sample() - .32f, .5f + Sample(), Sample() - .5f) * height;
                var bottom = color * .48f;
                bottom.a = 0;
                Triangle(basePoint - width, basePoint + width, tip, bottom, color * (.75f + Sample() * .58f));
            }
        }
        for (int boulder = 0; boulder < 105; boulder++)
        {
            float angle = Sample() * Mathf.PI * 2;
            var center = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (9 + Sample() * 8);
            float size = (.16f + Sample() * Sample()) * (index == 2 ? 2.4f : 1);
            var peak = center + new Vector3(.1f, .54f + Sample() * .27f, 0) * size;
            var stone = Color.Lerp(new Color(.24f, .22f, .18f), new Color(.54f, .51f, .43f), Sample());
            stone.a = 0;
            for (int j = 0; j < 8; j++)
            {
                Vector3 Ring(int k) =>
                    center +
                    new Vector3(Mathf.Cos(k * Mathf.PI / 4), -.04f, Mathf.Sin(k * Mathf.PI / 4)) * size;
                var a = Ring(j);
                var b = Ring(j + 1);
                var m = Vector3.Lerp(a, peak, .55f) + (a - center) * .28f;
                var n = Vector3.Lerp(b, peak, .55f) + (b - center) * .28f;
                var face = stone * (.67f + .28f * Mathf.Sin(j + 1));
                Triangle(a, b, m, face * .55f, face);
                Triangle(n, m, b, face, face * .55f);
                Triangle(m, n, peak, face * 1.26f, stone * 1.25f);
            }
        }
        border.Clear();
        border.SetVertices(vertices);
        border.SetColors(colors);
        border.SetTriangles(triangles, 0);
    }

    public void Atmosphere(float strength)
    {
        sky.SetFloat("_Portrait", strength);
        ground.SetFloat("_Portrait", strength);
        meadow.SetFloat("_Portrait", strength);
    }

    public void Shadows(ActorModel a, ActorModel b)
    {
        Vector3 left = a.transform.position;
        Vector3 right = b ? b.transform.position : Vector3.right * 90;
        ground.SetVector("_Left", new Vector4(left.x, left.z, 0, 0));
        ground.SetVector("_Right", new Vector4(right.x, right.z, 0, 0));
        ground.SetVector("_FootA", a.FootContact(true));
        ground.SetVector("_FootB", a.FootContact(false));
        ground.SetVector("_FootC", b ? b.FootContact(true) : Vector4.zero);
        ground.SetVector("_FootD", b ? b.FootContact(false) : Vector4.zero);
    }
}
}
