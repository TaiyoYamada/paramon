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
    readonly Texture2D launchBay;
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
        Object.Destroy(floor.GetComponent<Collider>());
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
    }

    public void Select(int index, bool inBay)
    {
        if (indoor != inBay)
        {
            indoor = inBay;
            edge.SetActive(!indoor);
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
        Color32 steel = new Color32(105, 117, 126, 0);
        Color32 trim = new Color32(200, 207, 215, 0);
        Color32 rubber = new Color32(47, 55, 69, 0);
        Color32 lamp = new Color32(255, 249, 212, 255);
        int[] faces = { 0, 1, 3, 2, 4, 6, 7, 5, 0, 4, 5, 1, 2, 3, 7, 6, 0, 2, 6, 4, 1, 5, 7, 3 };
        float[] light = { .87f, .70f, .49f, 1.15f, .66f, .78f };
        for (int side = 0; side < 4; side++)
        {
            Quaternion orientation = Quaternion.Euler(0, 90 * side, 0);
            void Beam(float x, float y, float z, float width, float height, float depth, Color32 paint,
                      float rake = 0)
            {
                for (int face = 0; face < 6; face++)
                {
                    int start = vertices.Count;
                    Color tint = (Color)paint * light[face];
                    tint.a = paint.a / 255f;
                    for (int k = 0; k < 4; k++)
                    {
                        int corner = faces[4 * face + k];
                        float h = ((corner >> 1 & 1) - .5f) * height;
                        Vector3 p = new Vector3(x + ((corner & 1) - .5f) * width, y + h,
                                                z + ((corner >> 2) - .5f) * depth + h * rake);
                        vertices.Add(orientation * p);
                        colors.Add(tint);
                    }
                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                    triangles.Add(start);
                    triangles.Add(start + 2);
                    triangles.Add(start + 3);
                }
            }

            for (int i = 0; i < 12; i++)
            {
                float x = (i - 5.5f) * 2.6f;
                Beam(x, .072f, 15.6f, 2.59f, .17f, .54f, rubber);
                Beam(x, .163f, 15.6f, 2.57f, .052f, .52f, steel);
                Beam(x, .094f, 15.319f, 1.82f, .041f, .03f, lamp);
                Beam(x, .52f, 15.85f, 2.59f, .045f, .058f, steel);
                Beam(x, .75f, 15.91f, 2.59f, .056f, .087f, trim);
                Beam(x - 1.27f, .44f, 15.81f, .064f, .69f, .12f, steel, .34f);
                if (i % 3 != 1)
                    continue;
                Beam(x, .37f, 15.51f, .71f, .63f, .36f, steel, .26f);
                Beam(x, .42f, 15.42f, .56f, .42f, .32f, rubber, .26f);
                Beam(x, .43f, 15.24f, .38f, .082f, .05f, lamp, .26f);
                Beam(x, .76f, 15.63f, .72f, .17f, .56f, trim);
                Beam(x, .89f, 15.65f, .56f, .105f, .42f, lamp);
                Beam(x, .96f, 15.65f, .65f, .06f, .48f, rubber);
            }
        }

        var mesh = new Mesh { name = "Flight deck" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.UploadMeshData(true);
        return mesh;
    }

    public void Atmosphere(float strength, float time)
    {
        ground.SetFloat("_WindTime", time);
        rail.SetFloat("_WindTime", time);
        sky.SetFloat("_WindTime", time);
        sky.SetFloat("_Portrait", strength);
        ground.SetFloat("_Portrait", strength);
    }

    public void Release()
    {
        mirror.targetTexture = null;
        Object.Destroy(actors);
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
        ground.SetVector("_RearLeft", b ? b.FootContact(2) : Vector4.zero);
        ground.SetVector("_RearRight", b ? b.FootContact(3) : Vector4.zero);
    }
}
}
