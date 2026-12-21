using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Paramon
{
internal sealed class Landscape
{
    readonly Camera mirror;
    readonly Shader reflection;
    readonly RenderTexture actors;
    readonly Material ground;
    readonly Material sky;
    readonly Material rail;
    readonly GameObject edge;
    readonly GameObject ferry;
    readonly Mesh ferryMesh;
    readonly Material hull;
    readonly Texture2D launchBay;
    readonly Material trafficPaint;
    readonly MeshFilter traffic;
    readonly Mesh[] fleets = new Mesh[3];
    static readonly Color[] Mist = { new Color32(180, 214, 231, 76), new Color32(46, 36, 85, 81),
                                     new Color32(31, 140, 166, 63) };
    static readonly float[] Drift = { 1.24f, -.81f, .32f };
    bool indoor;
    int location = -1;
    static readonly string[] Views = { "GrasslandSky", "RuinsSky", "FallsSky" };
    static readonly Color[] Deck = { new Color32(129, 125, 121, 255), new Color32(73, 69, 93, 255),
                                     new Color32(71, 96, 100, 255) };
    static readonly Color[] Marker = { new Color32(255, 166, 60, 255), new Color32(171, 148, 255, 255),
                                       new Color32(60, 252, 235, 255) };

    public Landscape(Transform root)
    {
        sky = new Material(Resources.Load<Shader>("Backdrop"));
        RenderSettings.skybox = sky;
        RenderSettings.customReflectionTexture = Resources.Load<Cubemap>("HangarLight");
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0;
        ground = new Material(Resources.Load<Shader>("Enamel"));
        // 床の粗さでぼけるため、反射には低解像度の色と輪郭だけを描く。
        actors = new RenderTexture(384, 256, 16, RenderTextureFormat.ARGB32) {
            name = "Floor reflection", useMipMap = true, autoGenerateMips = true,
            filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
        };
        mirror = new GameObject("Floor camera").AddComponent<Camera>();
        mirror.transform.SetParent(root, false);
        mirror.enabled = false;
        mirror.clearFlags = CameraClearFlags.SolidColor;
        mirror.backgroundColor = Color.clear;
        mirror.targetTexture = actors;
        mirror.useOcclusionCulling = false;
        reflection = Resources.Load<Shader>("Mirror");
        ground.SetTexture("_Actors", actors);
        var noise = SurfaceNoise.Texture;
        ground.SetTexture("_Noise", noise);
        sky.SetTexture("_Noise", noise);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.Destroy(floor.GetComponent<MeshCollider>());
        floor.transform.SetParent(root, false);
        floor.transform.localScale = Vector3.one * 3.6f;
        floor.GetComponent<Renderer>().sharedMaterial = ground;
        launchBay = Resources.Load<Texture2D>("LaunchBay");
        ground.SetTexture("_LaunchBay", launchBay);
        edge = new GameObject("Runway lights");
        edge.transform.SetParent(root, false);
        edge.AddComponent<MeshFilter>().sharedMesh = Runway();
        rail = new Material(Resources.Load<Shader>("Wild"));
        rail.SetFloat("_Terrain", 1);
        var renderer = edge.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = rail;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        traffic = new GameObject("Sky traffic").AddComponent<MeshFilter>();
        traffic.transform.SetParent(root, false);
        trafficPaint = new Material(Resources.Load<Shader>("SkyTrafficSurface"));
        var fleet = traffic.gameObject.AddComponent<MeshRenderer>();
        fleet.sharedMaterial = trafficPaint;
        fleet.shadowCastingMode = ShadowCastingMode.Off;
        fleet.receiveShadows = false;

        ferry = new GameObject("Skyport shuttle");
        ferry.transform.SetParent(root, false);
        ferryMesh = SkyFerry.Build();
        ferry.AddComponent<MeshFilter>().sharedMesh = ferryMesh;
        hull = new Material(Resources.Load<Shader>("Shuttle"));
        hull.SetTexture("_LaunchBay", launchBay);
        hull.SetTexture("_Opening", Resources.Load<Texture2D>("Opening"));
        var shuttle = ferry.AddComponent<MeshRenderer>();
        shuttle.shadowCastingMode = ShadowCastingMode.Off;
        shuttle.receiveShadows = false;
        shuttle.sharedMaterial = hull;
        ferry.SetActive(false);
    }

    public void Select(int index, bool inBay)
    {
        if (indoor != inBay)
        {
            indoor = inBay;
            edge.SetActive(!indoor);
            traffic.gameObject.SetActive(!indoor);
            ferry.SetActive(indoor);
            RenderSettings.reflectionIntensity = indoor ? .98f : 0;
            sky.SetFloat("_Indoor", indoor ? 1 : 0);
            ground.SetFloat("_Indoor", indoor ? 1 : 0);
            if (indoor)
            {
                sky.mainTexture = launchBay;
                Shader.SetGlobalFloat("_ParamonOutdoor", 0);
            }
            else
                location = -1;
        }
        if (indoor || location == index)
            return;
        location = index;
        if (!fleets[index])
            fleets[index] = SkyTraffic.Build(index);
        traffic.sharedMesh = fleets[index];
        trafficPaint.SetColor("_Mist", Mist[index]);
        ground.SetFloat("_Habitat", index);
        sky.mainTexture = Resources.Load<Texture2D>(Views[index]);
        sky.SetFloat("_Habitat", index);
        if (index == 2)
            sky.SetTexture("_Flow", Resources.Load<Texture2D>("RiverFlow"));
        Shader.SetGlobalTexture("_ParamonVista", sky.mainTexture);
        Shader.SetGlobalFloat("_ParamonOutdoor", 1);
        ground.SetColor("_Color", Deck[index]);
        ground.SetColor("_Marker", Marker[index]);
        rail.SetColor("_Marker", Marker[index]);
        rail.SetColor("_Color", Deck[index]);
    }

    // 風景は遠景だけを焼き込み、視差が出るレールと誘導灯はまとめて1つのメッシュにする。
    static Mesh Runway()
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var triangles = new List<int>();
        Color32 shell = new Color32(102, 116, 125, 0);
        Color32 titanium = new Color32(126, 141, 149, 0);
        Color32 gasket = new Color32(46, 54, 63, 0);
        Color32 lens = new Color32(205, 215, 220, 255);
        // 断面の座標は高さと奥行き。3 番目の成分は折り曲げた面ごとの明度。
        Vector3[] sill = { new Vector3(0, 15.28f, .49f),     new Vector3(.07f, 15.28f, .68f),
                           new Vector3(.17f, 15.40f, 1.02f), new Vector3(.17f, 15.92f, .93f),
                           new Vector3(.10f, 16.02f, .61f),  new Vector3(0, 16.02f, .48f) };
        Vector3[] lip = { new Vector3(.128f, 15.33f, .73f), new Vector3(.16f, 15.366f, 1.08f),
                          new Vector3(.174f, 15.405f, .98f), new Vector3(.158f, 15.425f, .64f) };
        Vector3[] handrail = { new Vector3(.62f, 15.8f, .62f),    new Vector3(.674f, 15.761f, .94f),
                               new Vector3(.723f, 15.81f, 1.12f), new Vector3(.723f, 15.93f, .9f),
                               new Vector3(.672f, 15.97f, .62f),  new Vector3(.62f, 15.93f, .47f) };
        Vector3[] spine = { new Vector3(.323f, 15.7f, .61f), new Vector3(.361f, 15.69f, 1.02f),
                            new Vector3(.382f, 15.75f, .86f), new Vector3(.337f, 15.79f, .54f) };
        Vector3[] upright = { new Vector3(.16f, 15.57f, .56f), new Vector3(.23f, 15.57f, .77f),
                              new Vector3(.654f, 15.824f, 1.02f), new Vector3(.654f, 15.924f, .69f),
                              new Vector3(.16f, 15.75f, .47f) };
        Vector3[] latch = { new Vector3(.162f, 15.42f, .63f), new Vector3(.226f, 15.52f, .94f),
                            new Vector3(.245f, 15.66f, 1.04f), new Vector3(.212f, 15.83f, .69f),
                            new Vector3(.162f, 15.84f, .51f) };
        Vector3[] lampHousing = { new Vector3(.093f, 15.30f, .55f),   new Vector3(.128f, 15.313f, .76f),
                                  new Vector3(.276f, 15.495f, 1.08f), new Vector3(.299f, 15.58f, .93f),
                                  new Vector3(.26f, 15.72f, .69f),    new Vector3(.155f, 15.75f, .48f) };
        Vector3[] lampSeat = { new Vector3(.149f, 15.33f, .77f), new Vector3(.228f, 15.426f, 1.03f),
                               new Vector3(.228f, 15.467f, .74f), new Vector3(.148f, 15.366f, .62f) };
        Vector3[] lampGlass = { new Vector3(.161f, 15.341f, .79f), new Vector3(.217f, 15.409f, 1.13f),
                                new Vector3(.218f, 15.44f, .93f), new Vector3(.16f, 15.366f, .73f) };
        Vector3[] approachLight = { new Vector3(.027f, 15.273f, .68f), new Vector3(.059f, 15.273f, .87f),
                                    new Vector3(.073f, 15.283f, .79f), new Vector3(.024f, 15.287f, .56f) };

        Vector3[] tower = { new Vector3(.03f, 15.95f, .61f),   new Vector3(.79f, 15.68f, .91f),
                            new Vector3(1.23f, 15.78f, 1.12f), new Vector3(1.28f, 16.03f, 1.28f),
                            new Vector3(1.06f, 16.35f, .87f),  new Vector3(.04f, 16.58f, .65f) };
        Vector3[] band = { new Vector3(.82f, 15.65f, .66f), new Vector3(.94f, 15.67f, 1.14f),
                           new Vector3(1.01f, 15.69f, .92f), new Vector3(1.02f, 15.86f, .6f),
                           new Vector3(.82f, 15.82f, .48f) };
        Vector3[] strip = { new Vector3(.592f, 15.74f, .70f), new Vector3(.634f, 15.73f, 1.07f),
                            new Vector3(.645f, 15.80f, .9f), new Vector3(.586f, 15.8f, .58f) };
        Vector3[] cap = { new Vector3(1.07f, 15.677f, .85f),   new Vector3(1.224f, 15.71f, .95f),
                          new Vector3(1.303f, 15.795f, 1.24f), new Vector3(1.303f, 16.03f, 1.10f),
                          new Vector3(1.22f, 16.13f, .71f),    new Vector3(1.15f, 16.06f, .52f) };
        Vector3[] collar = { new Vector3(.746f, 15.62f, .67f), new Vector3(.775f, 15.592f, 1.17f),
                             new Vector3(.797f, 15.59f, .95f), new Vector3(.809f, 15.78f, .80f) };
        const float corner = 15.6f;
        for (int side = 0; side < 4; side++)
        {
            Quaternion orientation = Quaternion.Euler(0, 90 * side, 0);
            void Extrude(Vector3[] profile, float left, float right, Color32 paint, bool continuous = false,
                         float taper = 0)
            {
                Vector3 End(Vector3 section, float x, float sign)
                {
                    // 端を 45 度で留めると、隣の辺と同じ断面でつながる。
                    float miter = continuous && Mathf.Abs(x) == corner ? section.y - corner : 0;
                    return orientation *
                           new Vector3(x + sign * (miter - taper * section.x), section.x, section.y);
                }

                for (int i = 0; i < profile.Length; i++)
                {
                    Vector3 a = profile[i];
                    Vector3 b = profile[(i + 1) % profile.Length];
                    Color32 tint = FaceTint(paint, a.z);
                    int start = vertices.Count;
                    vertices.Add(End(a, left, -1));
                    vertices.Add(End(a, right, 1));
                    vertices.Add(End(b, right, 1));
                    vertices.Add(End(b, left, -1));
                    for (int vertex = 0; vertex < 4; vertex++)
                        colors.Add(tint);
                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                    triangles.Add(start);
                    triangles.Add(start + 2);
                    triangles.Add(start + 3);
                }
                if (continuous)
                    return;
                for (int end = -1; end <= 1; end += 2)
                {
                    int start = vertices.Count;
                    Color32 tint = FaceTint(paint, .63f);
                    foreach (Vector3 section in profile)
                    {
                        vertices.Add(End(section, end < 0 ? left : right, end));
                        colors.Add(tint);
                    }
                    for (int i = 1; i < profile.Length - 1; i++)
                    {
                        triangles.Add(start);
                        triangles.Add(start + i);
                        triangles.Add(start + i + 1);
                    }
                }
            }

            for (int i = 0; i < 12; i++)
            {
                float left = i == 0 ? -corner : (i - 6) * 2.6f;
                float right = i == 11 ? corner : (i - 5) * 2.6f;
                float x = (left + right) * .5f;
                Extrude(sill, left, right, shell, true);
                Extrude(lip, left, right, titanium, true);
                Extrude(handrail, left, right, titanium, true);
                Extrude(spine, left, right, shell, true);
                Extrude(upright, x - .094f, x + .094f, shell, taper: .065f);
                Extrude(latch, x - .192f, x + .192f, titanium, taper: .20f);
                Extrude(approachLight, x - .82f, x + .82f, lens);
                if (i % 3 == 2)
                {
                    Extrude(tower, x - .58f, x + .58f, shell, taper: .19f);
                    Extrude(cap, x - .32f, x + .32f, titanium);
                    Extrude(collar, x - .43f, x + .43f, titanium);
                    Extrude(band, x - .368f, x + .368f, lens, taper: .09f);
                }
                else
                    Extrude(strip, x - 1.03f, x + 1.03f, lens);
                if (i % 3 == 1)
                {
                    float beacon = x + .88f;
                    Extrude(lampHousing, beacon - .37f, beacon + .37f, shell, taper: .53f);
                    Extrude(lampSeat, beacon - .25f, beacon + .25f, gasket, taper: .19f);
                    Extrude(lampGlass, beacon - .205f, beacon + .205f, lens, taper: .17f);
                }
            }
        }

        var mesh = new Mesh { name = "Flight deck" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.UploadMeshData(true);
        return mesh;
    }

    static Color32 FaceTint(Color32 paint, float light)
    {
        Color tint = (Color)paint * light;
        tint.a = paint.a / 255f;
        return tint;
    }

    public void Atmosphere(float strength, float time)
    {
        ground.SetFloat("_WindTime", time);
        rail.SetFloat("_WindTime", time);
        sky.SetFloat("_WindTime", time);
        sky.SetFloat("_Portrait", strength);
        ground.SetFloat("_Portrait", strength);
        if (!indoor)
        {
            traffic.transform.localRotation = Quaternion.Euler(0, time * Drift[location], 0);
            trafficPaint.SetFloat("_WindTime", time);
            return;
        }

        // 奥から手前へゆるく旋回する。両端は窓の外なので、次の便との切り替えは見えない。
        float flight = Capture.MotionTime >= 0 ? Capture.MotionTime : Capture.Still ? 2.98f : time;
        float t = Mathf.Repeat(flight + 3.9f, 16) - 8;
        float bank = t * .51f;
        float climb = Mathf.Sin(bank);
        float turn = Mathf.Cos(bank);
        const float speed = 4.1f;
        // スカーフの上を越え、右側の吹き出しに届く前に降りる。
        float crest = t + 1.03f;
        float rise = .48f * Mathf.Exp(-.5f * crest * crest);
        var position = new Vector3(t * speed, 3.35f - .86f * climb + rise, 35 - 4.15f * turn);
        var velocity = new Vector3(speed, -.86f * .51f * turn - crest * rise, 4.15f * .51f * climb);
        float yaw = -Mathf.Atan2(velocity.z, velocity.x) * Mathf.Rad2Deg;
        float pitch = Mathf.Asin(velocity.y / velocity.magnitude) * Mathf.Rad2Deg;
        ferry.transform.SetPositionAndRotation(position, Quaternion.Euler(10 * turn, yaw, pitch));
        hull.SetFloat("_Flight", flight);
    }

    public void Release()
    {
        mirror.targetTexture = null;
        Object.Destroy(actors);
        foreach (Mesh fleet in fleets)
            if (fleet)
                Object.Destroy(fleet);
        Object.Destroy(trafficPaint);
        Object.Destroy(ferryMesh);
        Object.Destroy(hull);
    }

    public void Shadows(Camera lens, ActorModel a, ActorModel b)
    {
        mirror.projectionMatrix = lens.projectionMatrix;
        mirror.worldToCameraMatrix = lens.worldToCameraMatrix * Matrix4x4.Scale(new Vector3(1, -1, 1));
        mirror.RenderWithShader(reflection, "ParamonMirror");
        Vector3 left = a.transform.position;
        Vector3 right = b ? b.transform.position : Vector3.right * 90;
        ground.SetVector("_Left", new Vector4(left.x, left.z, 0, 0));
        ground.SetVector("_Right", new Vector4(right.x, right.z, 0, 0));
        ground.SetVector("_FootA", a.FootContact(0));
        ground.SetVector("_FootB", a.FootContact(1));
        ground.SetVector("_FootC", b ? b.FootContact(0) : Vector4.zero);
        ground.SetVector("_FootD", b ? b.FootContact(1) : Vector4.zero);
        var rival = b ? b : a;
        ground.SetVector("_RearLeft", rival.FootContact(2));
        ground.SetVector("_RearRight", rival.FootContact(3));
    }
}
}
