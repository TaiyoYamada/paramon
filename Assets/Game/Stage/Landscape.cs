using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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
    readonly MeshFilter border;
    readonly Mesh[] terrain = new Mesh[3];
    readonly Texture2D noise;
    int location = -1;
    static readonly string[] Views = { "GrasslandSky", "RuinsSky", "FallsSky" };
    static readonly string[] Surfaces = { "park_dirt", "forest_floor", "grass_path_2" };
    static readonly Color[] Soil = { new Color32(176, 149, 111, 255), new Color32(136, 112, 80, 255),
                                     new Color32(146, 139, 124, 255) };
    static readonly Color[] Grass = { new Color32(131, 146, 75, 255), new Color32(84, 113, 66, 255),
                                      new Color32(105, 131, 104, 255) };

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
                float u = x / 256f, v = y / 256f;
                float Tile(int columns, int rows, int offset)
                {
                    float px = u * columns + offset, py = v * rows + offset;
                    float near =
                        Mathf.Lerp(Mathf.PerlinNoise(px, py), Mathf.PerlinNoise(px - columns, py), u);
                    float far = Mathf.Lerp(Mathf.PerlinNoise(px, py - rows),
                                           Mathf.PerlinNoise(px - columns, py - rows), u);
                    return Mathf.Lerp(near, far, v);
                }

                float shape = .65f * Tile(7, 7, 0) + .35f * Tile(15, 13, 18);
                float fibers = .6f * Tile(51, 92, 37) + .4f * Tile(91, 53, 113);
                float grains = .58f * Tile(128, 128, 70) + .42f * (float)random.NextDouble();
                pixels[y * 256 + x] =
                    new Color32((byte)(shape * 255), (byte)(fibers * 255), (byte)(grains * 255), 255);
            }
        noise.SetPixels32(pixels);
        noise.Apply(true, true);
        noise.anisoLevel = 4;
        ground.SetTexture("_Noise", noise);
        sky.SetTexture("_Noise", noise);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.Destroy(floor.GetComponent<Collider>());
        floor.transform.SetParent(root, false);
        floor.transform.localScale = Vector3.one * 3.6f;
        floor.GetComponent<Renderer>().sharedMaterial = ground;
        launchBay = Resources.Load<Texture2D>("LaunchBay");
        ground.SetTexture("_LaunchBay", launchBay);
        edge = new GameObject("Meadow");
        edge.transform.SetParent(root, false);
        border = edge.AddComponent<MeshFilter>();
        meadow = new Material(Resources.Load<Shader>("Wild"));
        meadow.SetFloat("_Terrain", 1);
        var renderer = edge.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = meadow;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    public void Select(int index, bool inBay)
    {
        if (indoor != inBay)
        {
            indoor = inBay;
            edge.SetActive(!indoor);
            RenderSettings.customReflectionTexture = indoor ? Resources.Load<Cubemap>("HangarLight") : null;
            RenderSettings.defaultReflectionMode =
                indoor ? DefaultReflectionMode.Custom : DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = indoor ? .98f : 1;
            sky.SetFloat("_Indoor", indoor ? 1 : 0);
            ground.SetFloat("_Indoor", indoor ? 1 : 0);
            if (indoor)
                sky.mainTexture = launchBay;
            else
                location = -1;
        }
        if (indoor || location == index)
            return;
        location = index;
        sky.mainTexture = Resources.Load<Texture2D>(Views[index]);
        sky.SetFloat("_Habitat", index);
        if (index == 2)
            sky.SetTexture("_Flow", Resources.Load<Texture2D>("RiverFlow"));
        ground.SetTexture("_Base", Resources.Load<Texture2D>(Surfaces[index] + "_diff_1k"));
        ground.SetTexture("_Detail", Resources.Load<Texture2D>(Surfaces[index] + "_nor_gl_1k"));
        ground.SetColor("_Color", Soil[index]);
        ground.SetColor("_Grass", Grass[index]);
        ground.SetFloat("_Habitat", index);
        meadow.SetFloat("_Habitat", index);
        if (!terrain[index])
            terrain[index] = BuildTerrain(index);
        border.sharedMesh = terrain[index];
    }

    static Mesh BuildTerrain(int index)
    {
        var random = new System.Random(111 + index);
        float Sample() => (float)random.NextDouble();
        var vertices = new List<Vector3>(36000);
        var colors = new List<Color32>(36000);
        var triangles = new List<int>(62000);
        Color grass = Grass[index];
        Color root = Color.Lerp(grass, Soil[index], .42f) * .72f;

        void Vertex(Vector3 point, Color color, float flex)
        {
            color.a = flex;
            vertices.Add(point);
            colors.Add(color);
        }

        void Blade(Vector3 foot, Vector3 reach, float height, float width, Color lower, Color upper,
                   float flex, float baseFlex = 0)
        {
            var side = Vector3.Cross(Vector3.up, reach).normalized * width;
            var middle = foot + reach * .38f + Vector3.up * height * .64f;
            var tip = foot + reach + Vector3.up * height;
            int first = vertices.Count;
            Vertex(foot - side * .45f, lower, baseFlex);
            Vertex(foot + side * .45f, lower, baseFlex);
            Vertex(middle - side, Color.Lerp(lower, upper, .71f), Mathf.Lerp(baseFlex, flex, .4f));
            Vertex(middle + side, Color.Lerp(lower, upper, .92f), Mathf.Lerp(baseFlex, flex, .4f));
            Vertex(tip, upper, flex);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first + 1);
            triangles.Add(first + 3);
            triangles.Add(first + 2);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
            triangles.Add(first + 4);
        }

        // 茎の折れ点を境に、頂点と同じ2本の線分に沿って葉の付け根を決める。
        Vector3 Branch(Vector3 center, Vector3 reach, float height, float flexibility, float t,
                       out float baseFlex)
        {
            float lower = Mathf.Clamp01(t / .38f);
            float upper = Mathf.Clamp01((t - .38f) / .62f);
            // Wild では曲げの量が頂点のアルファの二乗に比例する。
            baseFlex = flexibility * Mathf.Sqrt(.16f * lower + .84f * upper);
            return center + reach * t + Vector3.up * (height * (.64f * lower + .36f * upper));
        }

        Color tipColor = index == 0   ? new Color(.73f, .69f, .35f)
                         : index == 1 ? new Color(.50f, .64f, .37f)
                                      : new Color(.52f, .68f, .51f);
        int accents = 0;
        for (int patch = 0; patch < 2350; patch++)
        {
            float angle = Sample() * Mathf.PI * 2;
            float radius = 2.15f + 15.5f * Sample();
            var center = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius;
            float colony = Mathf.PerlinNoise(center.x * .32f + 17, center.z * .32f + index * 9);
            float cover = Mathf.SmoothStep(.10f, 1, (colony - .27f) / .43f);
            if (Sample() > .34f + cover * .65f)
                continue;
            float margin = Mathf.SmoothStep(.12f, 1, (radius - 2.8f + (colony - .5f) * 3.1f) / 5.6f);
            float height = (.14f + Sample() * .40f) * margin * (.72f + cover * .46f);
            if (index == 2)
                height *= .69f;
            var upper = Color.Lerp(grass, tipColor, .1f + Sample() * .85f);
            for (int blade = 0; blade < 4; blade++)
            {
                float heading = Sample() * Mathf.PI * 2;
                var direction = new Vector3(Mathf.Cos(heading), 0, Mathf.Sin(heading));
                var foot = center + direction * (.025f + Sample() * .17f);
                float length = height * (.64f + Sample() * .54f);
                Blade(foot, direction * length * (.47f + Sample() * .62f), length,
                      length * (.051f + Sample() * .083f), root, upper * (.82f + Sample() * .22f), .72f);
            }

            if (radius < 7 || accents >= 105 || Sample() > (index == 2 ? .065f : .095f))
                continue;
            accents++;
            if (index == 1)
            {
                for (int frond = 0; frond < 3; frond++)
                {
                    float heading = angle + frond * 2.4f;
                    var forward = new Vector3(Mathf.Cos(heading), 0, Mathf.Sin(heading));
                    var across = Vector3.Cross(Vector3.up, forward);
                    float length = .22f + Sample() * .20f;
                    Blade(center, forward * length, .21f, .013f, root, upper, .65f);
                    for (int joint = 1; joint <= 3; joint++)
                    {
                        float t = joint / 4f;
                        var stem = Branch(center, forward * length, .21f, .65f, t, out float flex);
                        float leaflet = length * (.5f - t * .32f);
                        for (int side = -1; side <= 1; side += 2)
                            Blade(stem, (forward * .6f + across * side) * leaflet, .028f, leaflet * .19f,
                                  grass, tipColor, flex + .12f, flex);
                    }
                }
            }
            else
            {
                float stalk = .20f + Sample() * (index == 0 ? .32f : .16f);
                var bend = new Vector3(.075f, 0, -.024f) * (stalk / .4f);
                Blade(center, bend, stalk + .035f, .011f, root, upper, .82f);
                Color seed = index == 0 ? new Color(.82f, .72f, .46f) : new Color(.73f, .76f, .64f);
                for (int tier = 0; tier < 3; tier++)
                {
                    float t = .78f + tier * .09f;
                    var grain = Branch(center, bend, stalk + .035f, .82f, t, out float flex);
                    float side = tier % 2 == 0 ? 1 : -1;
                    Blade(grain, new Vector3(side * .047f, 0, -.018f), .056f, .016f, upper, seed, .85f, flex);
                }
            }
        }

        Color stone = index == 0   ? new Color(.57f, .53f, .44f)
                      : index == 1 ? new Color(.48f, .49f, .41f)
                                   : new Color(.49f, .52f, .54f);
        Vector3 gravel = Vector3.zero;
        for (int rock = 0; rock < 185; rock++)
        {
            float angle = Sample() * Mathf.PI * 2;
            var direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            bool pebble = rock < 134;
            bool cluster = pebble && rock % 3 != 0;
            float radius = pebble ? 2.4f + Sample() * 12 : 9 + Sample() * 8;
            var center = cluster ? gravel + direction * (.10f + Sample() * .34f) : direction * radius;
            if (pebble && !cluster)
                gravel = center;
            float size = pebble ? (cluster ? .025f + Sample() * .070f : .035f + Sample() * .10f)
                                : .24f + Sample() * (index == 2 ? 1.04f : .62f);
            if (!pebble && index == 2)
            {
                float outcrop = Mathf.PerlinNoise(center.x * .17f + 5, center.z * .17f + 13);
                size *= Mathf.Lerp(.18f, .94f, Mathf.SmoothStep(0, 1, (outcrop - .39f) / .32f));
            }
            float height = size * (.19f + Sample() * .35f);
            var tint = stone * (.86f + Sample() * .33f);
            var cap = Color.Lerp(tint, grass, index == 1 && !pebble ? .23f : .08f);
            var sunlit = Color.Lerp(cap, new Color(.72f, .68f, .60f), .42f);
            float stretch = .52f + Sample() * .64f;
            int first = vertices.Count;
            const int corners = 7;
            for (int corner = 0; corner < corners; corner++)
            {
                float heading = angle + corner * Mathf.PI * 2 / corners;
                var slope = new Vector3(Mathf.Cos(heading), 0, Mathf.Sin(heading) * stretch);
                slope *= size * (.81f + Sample() * .34f);
                float light = .5f + .5f * Mathf.Cos(heading + .9f);
                Vertex(center + slope * .87f, Color.Lerp(tint, Soil[index], .35f) * .73f, 0);
                Vertex(center + slope + Vector3.up * height * .43f, Color.Lerp(tint * .80f, cap, light), 0);
                Vertex(center + slope * .53f + Vector3.up * height * (.77f + Sample() * .21f),
                       Color.Lerp(cap, sunlit, light), 0);
            }

            int top = vertices.Count;
            Vertex(center + new Vector3(size * .1f, height, -.07f * size), sunlit, 0);
            for (int corner = 0; corner < corners; corner++)
            {
                int a = first + corner * 3;
                int b = first + (corner + 1) % corners * 3;
                for (int band = 0; band < 2; band++)
                {
                    triangles.Add(a + band);
                    triangles.Add(b + band);
                    triangles.Add(a + band + 1);
                    triangles.Add(b + band);
                    triangles.Add(b + band + 1);
                    triangles.Add(a + band + 1);
                }
                triangles.Add(a + 2);
                triangles.Add(b + 2);
                triangles.Add(top);
            }
        }

        var mesh = new Mesh { name = "Outdoor terrain" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.UploadMeshData(true);
        return mesh;
    }

    public void Atmosphere(float strength, float time)
    {
        ground.SetFloat("_WindTime", time);
        meadow.SetFloat("_WindTime", time);
        sky.SetFloat("_WindTime", time);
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
        ground.SetVector("_FootA", a.FootContact(0));
        ground.SetVector("_FootB", a.FootContact(1));
        ground.SetVector("_FootC", b ? b.FootContact(0) : Vector4.zero);
        ground.SetVector("_FootD", b ? b.FootContact(1) : Vector4.zero);
        ground.SetVector("_RearLeft", b ? b.FootContact(2) : Vector4.zero);
        ground.SetVector("_RearRight", b ? b.FootContact(3) : Vector4.zero);
    }
}
}
