using System;
using System.IO;
using Paramon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PortraitStudio
{
    const string Output = "Assets/Game/Presentation/Resources/Portraits";
    const int Size = 512;
    const int Samples = Size * 2;

    public static void Render()
    {
        Directory.CreateDirectory(Output);
        var scene = EditorSceneManager.NewPreviewScene();
        var previousTarget = RenderTexture.active;
        var target = RenderTexture.GetTemporary(Samples, Samples, 24, RenderTextureFormat.ARGB32);
        var readback = new Texture2D(Samples, Samples, TextureFormat.RGBA32, false);
        var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        try
        {
            var studio = new GameObject("Portrait Studio");
            SceneManager.MoveGameObjectToScene(studio, scene);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(studio.transform, false);
            camera.scene = scene;
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 16;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.renderingPath = RenderingPath.Forward;
            camera.targetTexture = target;

            AddLight(studio.transform, "Key", new Vector3(-.5f, .7f, 1), new Color(1, .91f, .81f), 1.35f);
            AddLight(studio.transform, "Fill", new Vector3(1, .25f, .45f), new Color(.76f, .85f, 1), .74f);
            AddLight(studio.transform, "Rim", new Vector3(.35f, .8f, -1), new Color(.81f, .91f, 1), .97f);

            for (int hat = 0; hat <= 2; hat++)
                for (int face = 0; face <= 2; face++)
                {
                    var actor = ActorModel.Create(studio.transform, 0, new[] { hat, face, 0, 0, 0, 0 });
                    var head = actor.transform.Find("Body/Head");
                    foreach (var mesh in actor.GetComponentsInChildren<MeshRenderer>())
                        mesh.enabled = mesh.transform.IsChildOf(head);
                    Frame(camera, head.GetComponentsInChildren<MeshFilter>(), new Vector3(.23f, .11f, 1),
                          false);
                    Write(camera, target, readback, image, $"Head{hat}{face}");
                    Object.DestroyImmediate(actor.gameObject);
                }

            foreach (var light in studio.GetComponentsInChildren<Light>())
                light.intensity *= .60f;

            for (int slot = 0; slot < 6; slot++)
                for (int option = 1; option <= 2; option++)
                {
                    var outfit = new int[6];
                    outfit[slot] = option;
                    var actor = ActorModel.Create(studio.transform, 0, outfit);
                    string piece = $"Wear{slot}{option}";
                    var parts = Array.FindAll(
                        actor.GetComponentsInChildren<MeshFilter>(),
                        part => part.transform.parent.name.StartsWith(piece, StringComparison.Ordinal));
                    foreach (var renderer in actor.GetComponentsInChildren<MeshRenderer>())
                        renderer.enabled =
                            renderer.transform.parent.name.StartsWith(piece, StringComparison.Ordinal);

                    if (piece == "Wear21" || slot == 3 || slot == 4)
                    {
                        foreach (var joint in actor.GetComponentsInChildren<Transform>())
                        {
                            if (!joint.name.StartsWith(piece, StringComparison.Ordinal))
                                continue;
                            if (joint.name == "Wear21")
                                continue;

                            bool left = joint.name.EndsWith("Left", StringComparison.Ordinal);
                            float side = left ? -1 : 1;
                            if (slot == 2)
                            {
                                joint.localPosition += new Vector3(-side * .037f, .104f, -.018f);
                            }
                            else if (slot == 3)
                            {
                                // 素体の股関節と膝の間隔を詰め、左右の布を一着に見せる。
                                float lift =
                                    joint.name.StartsWith("Wear32Knee", StringComparison.Ordinal) ? .139f : 0;
                                joint.localPosition +=
                                    new Vector3(-side * (option == 1 ? .039f : .052f), lift, 0);
                            }
                            else
                            {
                                // 片足を少し手前に出し、甲と側面の両方が読めるように並べる。
                                float lower =
                                    joint.name.StartsWith("Wear42Top", StringComparison.Ordinal) ? -.022f : 0;
                                joint.localPosition += new Vector3(side * .025f, lower, side * .058f);
                            }
                        }
                    }

                    var view = (slot, option) switch {
                        (0, 1) => new Vector3(.72f, .47f, 1),  (0, 2) => new Vector3(.38f, .25f, 1),
                        (1, 1) => new Vector3(.18f, .14f, 1),  (1, 2) => new Vector3(.25f, .20f, 1),
                        (2, 1) => new Vector3(.16f, .14f, 1),  (2, 2) => new Vector3(1.6f, .14f, 1),
                        (3, _) => new Vector3(.14f, .13f, 1),  (4, _) => new Vector3(.62f, .42f, 1),
                        (5, 1) => new Vector3(.16f, .14f, -1),
                        _ => new Vector3(.24f, .17f, -1),
                    };
                    Frame(camera, parts, view, false, 1.045f);
                    Write(camera, target, readback, image, piece);
                    Object.DestroyImmediate(actor.gameObject);
                }

            // 触角や翼の先で決まる外接枠から、カードの名前に目が隠れない位置に寄せる。
            float[] zoom = { 1, .95f, .94f, .89f, .95f, .96f, .95f, .97f, .94f, .98f, .97f };
            var lights = studio.GetComponentsInChildren<Light>();
            float[] exposure = { 0, .66f, .50f, .57f, .49f, .32f, .55f, .52f, .32f, .44f, .53f };
            for (int species = 1; species <= 10; species++)
            {
                lights[0].intensity = 1.40f * exposure[species];
                lights[1].intensity = .45f * exposure[species];
                lights[2].intensity = 1.1f * exposure[species];
                for (int style = 0; style < ActorModel.Styles; style++)
                {
                    int model = 1 + (species - 1) * ActorModel.Styles + style;
                    var actor = ActorModel.Create(studio.transform, model, null);
                    var head = actor.transform.Find("Body/Head");
                    var view = new Vector3(species == 6 ? .14f : .30f, species == 9 ? .04f : .14f, 1);
                    Frame(camera, head.GetComponentsInChildren<MeshFilter>(), view, true, zoom[species]);
                    Write(camera, target, readback, image,
                          style == 0 ? species.ToString() : $"{species}-{style}");
                    Object.DestroyImmediate(actor.gameObject);
                }
            }
        }
        finally
        {
            RenderTexture.active = previousTarget;
            EditorSceneManager.ClosePreviewScene(scene);
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(readback);
            Object.DestroyImmediate(image);
        }
        AssetDatabase.Refresh();
    }

    static void AddLight(Transform parent, string name, Vector3 source, Color color, float intensity)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.rotation = Quaternion.LookRotation(-source);
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.renderMode = LightRenderMode.ForcePixel;
    }

    static void Frame(Camera camera, MeshFilter[] parts, Vector3 view, bool bust, float padding = 1.27f)
    {
        var rotation = Quaternion.LookRotation(-view);
        var inverse = Quaternion.Inverse(rotation);
        Vector2 min = Vector2.one * float.PositiveInfinity;
        Vector2 max = Vector2.one * float.NegativeInfinity;
        foreach (var part in parts)
        {
            var bounds = part.sharedMesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3((corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                                        (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                                        (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                Vector2 projected = inverse * part.transform.TransformPoint(point);
                min = Vector2.Min(min, projected);
                max = Vector2.Max(max, projected);
            }
        }
        float partHeight = max.y - min.y;
        if (bust)
            min.y -= partHeight * .46f;
        float side = Mathf.Max(max.x - min.x, max.y - min.y) * (bust ? 1.13f * padding : padding);
        Vector2 center = (min + max) * .5f;
        if (bust)
            center.y = max.y - side * .44f / padding;
        camera.orthographicSize = side * .5f;
        camera.transform.SetPositionAndRotation(rotation * new Vector3(center.x, center.y, -6), rotation);
    }

    static void Write(Camera camera, RenderTexture target, Texture2D readback, Texture2D image, string file)
    {
        camera.Render();
        RenderTexture.active = target;
        readback.ReadPixels(new Rect(0, 0, Samples, Samples), 0, 0);
        var pixels = readback.GetRawTextureData<Color32>();
        var thumbnail = image.GetRawTextureData<Color32>();
        // 透明側をまたぐ輪郭の色は、被写体が写ったサンプルから取る。
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int offset = y * 2 * Samples + x * 2;
                Color32 a = pixels[offset];
                Color32 b = pixels[offset + 1];
                Color32 c = pixels[offset + Samples];
                Color32 d = pixels[offset + Samples + 1];
                int alpha = a.a + b.a + c.a + d.a;
                if (alpha == 0)
                    thumbnail[y * Size + x] = new Color32(0, 0, 0, 0);
                else
                    thumbnail[y * Size + x] =
                        new Color32((byte)((a.r * a.a + b.r * b.a + c.r * c.a + d.r * d.a) / alpha),
                                    (byte)((a.g * a.a + b.g * b.a + c.g * c.a + d.g * d.a) / alpha),
                                    (byte)((a.b * a.a + b.b * b.a + c.b * c.a + d.b * d.a) / alpha),
                                    (byte)((alpha + 2) / 4));
            }
        File.WriteAllBytes(Path.Combine(Output, file + ".png"), image.EncodeToPNG());
    }
}
