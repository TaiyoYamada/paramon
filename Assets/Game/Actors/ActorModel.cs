using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Paramon
{
public sealed class ActorModel : MonoBehaviour
{
    sealed class Geometry
    {
        public string[] Names;
        public int[] Parents;
        public Vector3[] Pivots;
        public readonly List<Surface> Surfaces = new List<Surface>();
    }

    sealed class Surface
    {
        public int Joint;
        public Mesh Mesh;
        public Material Material;
    }

    static readonly Geometry[] geometry = new Geometry[11];
    static Material[] palette;
    readonly Dictionary<string, Transform> joints = new Dictionary<string, Transform>();
    int species;
    static readonly string[] sides = { "Left", "Right" };

    public static ActorModel Create(Transform parent, int model, int[] outfit)
    {
        var actor = new GameObject("Actor " + model).AddComponent<ActorModel>();
        actor.transform.SetParent(parent, false);
        actor.species = model == 0 ? 0 : 1 + (model - 1) / 5;
        var shape = geometry[actor.species] ?? (geometry[actor.species] = Load(actor.species));
        var nodes = new Transform[shape.Names.Length];
        for (int i = 0; i < nodes.Length; i++)
        {
            string name = shape.Names[i];
            var node = new GameObject(name).transform;
            nodes[i] = node;
            node.SetParent(shape.Parents[i] < 0 ? actor.transform : nodes[shape.Parents[i]], false);
            node.localPosition = shape.Pivots[i];
            if (name.StartsWith("Wear"))
            {
                int slot = name[4] - '0';
                int option = name[5] - '0';
                node.gameObject.SetActive(outfit != null && slot < outfit.Length && outfit[slot] == option);
            }
            else if (name.StartsWith("Base"))
            {
                int slot = name[4] - '0';
                node.gameObject.SetActive(outfit == null || slot >= outfit.Length || outfit[slot] == 0);
            }
            actor.joints.Add(name, node);
        }

        foreach (var surface in shape.Surfaces)
        {
            var part = new GameObject(surface.Material.name);
            part.transform.SetParent(nodes[surface.Joint], false);
            part.AddComponent<MeshFilter>().sharedMesh = surface.Mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = surface.Material;
        }

        return actor;
    }

    static Vector3 ReadPoint(BinaryReader reader)
    {
        return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }

    static Geometry Load(int species)
    {
        var source = Resources.Load<TextAsset>("ParamonActors/" + species.ToString("D2"));
        using var reader = new BinaryReader(new MemoryStream(source.bytes));
        int joints = reader.ReadUInt16();
        var shape = new Geometry { Names = new string[joints], Parents = new int[joints],
                                   Pivots = new Vector3[joints] };
        for (int i = 0; i < joints; i++)
        {
            int length = reader.ReadByte();
            shape.Names[i] = Encoding.ASCII.GetString(reader.ReadBytes(length));
            shape.Parents[i] = reader.ReadInt16();
            shape.Pivots[i] = ReadPoint(reader);
        }
        int colors = reader.ReadUInt16();
        var shader = Resources.Load<Shader>("ActorSurface");
        bool first = palette == null;
        if (first)
            palette = new Material[colors];
        for (int i = 0; i < colors; i++)
        {
            var color = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);
            float metallic = reader.ReadSingle();
            float gloss = reader.ReadSingle();
            float emission = reader.ReadSingle();
            if (first)
            {
                var material = new Material(shader) { name = "Surface " + i, color = color };
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Glossiness", gloss);
                material.SetColor("_EmissionColor", (Color)color * emission);
                palette[i] = material;
            }
        }

        int surfaces = reader.ReadUInt16();
        for (int i = 0; i < surfaces; i++)
        {
            int joint = reader.ReadUInt16();
            int material = reader.ReadUInt16();
            int points = reader.ReadUInt16();
            int indices = (int)reader.ReadUInt32();
            var vertices = new Vector3[points];
            var normals = new Vector3[points];
            var triangles = new int[indices];
            for (int k = 0; k < points; k++)
            {
                vertices[k] = ReadPoint(reader);
                normals[k] = new Vector3(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) / 32767;
            }
            for (int k = 0; k < indices; k++)
                triangles[k] = reader.ReadUInt16();
            var mesh = new Mesh { name = shape.Names[joint], vertices = vertices, normals = normals,
                                  triangles = triangles };
            mesh.UploadMeshData(true);
            shape.Surfaces.Add(new Surface { Joint = joint, Mesh = mesh, Material = palette[material] });
        }
        return shape;
    }

    public Vector4 FootContact(bool left)
    {
        if (!joints.TryGetValue(left ? "LeftFoot" : "RightFoot", out var ankle))
            return Vector4.zero;
        var sole = ankle.TransformPoint(new Vector3(0, -.17f, .09f));
        return new Vector4(sole.x, sole.z, Mathf.Clamp01(1 - sole.y * 6), 0);
    }

    void Turn(string name, float pitch = 0, float yaw = 0, float roll = 0)
    {
        if (joints.TryGetValue(name, out var joint))
            joint.localRotation = Quaternion.Euler(pitch, yaw, roll);
    }

    public void Pose(string action, float phase)
    {
        bool running = action == "run" || action == "approach" || action == "retreat" || action == "dodge";
        float breath = Mathf.Sin(phase * 4);
        float speed = species == 1 ? 11 : species == 2 || species == 6 ? 20 : 15;
        float gait = Mathf.Sin(phase * speed);
        float stride = running ? gait : 0;
        float push = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .48f));
        float recoil = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .28f));
        float sink = 0, tilt = 0, twist = 0, look = 0, arms = 0, guard = 0, spread = 0;
        float headYaw = 0, lean = 0, wave = 0;
        float hip = 0, victory = 0;
        bool planted = false;
        switch (action)
        {
        case "home":
            float shift = Mathf.Sin(phase * .94f);
            float glance = Mathf.Sin(phase * .72f);
            planted = true;
            twist = 5;
            look = -3 + Mathf.Sin(phase * 1.4f) * 4;
            headYaw = 16 * glance * Mathf.Abs(glance);
            arms = -5 - shift * 4;
            spread = 5 + shift * 2;
            hip = 1;
            break;
        case "award":
            planted = true;
            twist = 8;
            victory = Mathf.SmoothStep(0, 1, (phase - .12f) / .42f);
            look = -7 - 10 * victory;
            headYaw = -5;
            hip = 1;
            spread = 9;
            break;
        case "tryAgain":
            planted = true;
            float recover = Mathf.SmoothStep(0, 1, (phase - .45f) / 1.4f);
            look = Mathf.Lerp(22, -5, recover) + breath * 2;
            headYaw = -12 * (1 - recover);
            hip = recover * .84f;
            spread = 6;
            break;
        case "draw":
            planted = true;
            float shrug = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / 1.2f));
            look = -3 + breath * 2;
            headYaw = 12 * shrug;
            arms = -19 * shrug;
            spread = 6 + 19 * shrug;
            guard = -30 * shrug;
            break;
        case "greet":
            float lift = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .91f));
            wave = Mathf.SmoothStep(0, 1, lift * 1.6f);
            sink = -.14f * lift + .047f * Mathf.Sin(phase / .91f * Mathf.PI * 2) * lift;
            lean = -9 * lift;
            twist = -13 * lift;
            look = -14 * lift;
            headYaw = 9 * lift;
            arms = -8 - 20 * lift;
            spread = 8 + 10 * lift;
            break;
        case "run":
        case "approach":
            tilt = 12;
            break;
        case "retreat":
            tilt = -8;
            break;
        case "dodge":
            twist = 22 * push;
            spread = 21 * push;
            break;
        case "charge":
            sink = .14f;
            tilt = 13;
            arms = -21 - 14 * breath;
            spread = 27;
            break;
        case "attack":
        case "shoot":
        case "projectile":
            arms = (-70 + 12 * recoil);
            twist = -12 * push;
            spread = 20;
            break;
        case "ability":
            sink = species == 1 || species == 9 ? .11f * push : 0;
            tilt = species == 1 || species == 9 ? 22 * push : -15 * push;
            twist = species == 2 || species == 6 ? -26 * push : 0;
            spread = 48 * push;
            arms = -92 * push;
            break;
        case "melee":
            arms = -40 * push;
            twist = -37 * push;
            tilt = 22 * push;
            break;
        case "guard":
            sink = .12f;
            arms = -30;
            guard = -96;
            tilt = 8;
            spread = -12;
            break;
        case "heal":
        case "recover":
            arms = -24 - 10 * breath;
            spread = 27;
            look = -13;
            break;
        case "refill":
        case "recharge":
            sink = .07f;
            spread = 33;
            look = -20 - 5 * breath;
            break;
        case "hit":
            float jolt = (1 - Mathf.Clamp01(phase / .31f)) * Mathf.Min(1, phase / .043f);
            tilt = -20 * jolt;
            twist = -16 * jolt;
            spread = 32 * jolt;
            sink = .10f * jolt;
            break;
        case "win":
            arms = -121 + 14 * breath;
            spread = 25;
            look = -19;
            sink = -.11f * Mathf.Abs(gait);
            break;
        case "lose":
            sink = .22f * Mathf.Clamp01(phase * 4);
            tilt = 18;
            look = 18;
            spread = 8;
            break;
        }

        var body = joints["Body"];
        float jump = running ? .04f * Mathf.Abs(gait) : 0;
        if (species == 7 || species == 8 || species == 10)
            jump += .055f + .047f * breath;
        body.localPosition = Vector3.up * (planted ? 0 : jump - sink + .014f * breath);
        Turn("Body", tilt, twist, lean + stride * 4);
        Turn("Head", look - tilt * .54f, headYaw - twist * .55f, -stride * 5 - lean * .45f);
        Turn("Tail", -5 * breath + tilt / 3, stride * 28 + breath * 8);
        float gape = action == "ability"                       ? 36 * push
                     : action == "melee" || action == "attack" ? 22 * push
                                                               : 2;
        Turn("Jaw", gape + breath * 3);
        for (int i = 0; i < 2; i++)
        {
            string side = sides[i];
            float mirror = i == 0 ? -1 : 1;
            float step = stride * mirror;
            Turn(side + "Ear", -4 * breath - tilt / 5, 0, mirror * (3 * breath + 7 * recoil));
            Turn(side + "Leg", step * 40 - sink * 160);
            Turn(side + "Shin", Mathf.Max(0, -step) * 53 + sink * 270);
            Turn(side + "Foot", -Mathf.Max(0, -step) * 19 - sink * 130);
            float strike = i == 1 && action == "melee" ? 43 * push : 0;
            float salute = i == 1 ? wave : 0;
            float handOnHip = i == 1 ? hip : 0;
            float fist = i == 0 ? victory : 0;
            Turn(side + "Arm", -step * 36 + arms - strike - 81 * salute - handOnHip * 7 - fist * 111, 0,
                 mirror * (spread + 11 * salute + handOnHip * 20 + fist * 9));
            Turn(side + "Forearm",
                 -Mathf.Abs(step) * 30 + guard - (24 + 24 * Mathf.Sin(phase * 24)) * salute - handOnHip * 9 -
                     fist * 36,
                 mirror * -guard * .34f, -mirror * handOnHip * 65);
            float wing = running ? gait * 28 : breath * (species == 6 ? 19 : 12);
            if (action == "ability")
                wing += species == 7 ? -35 * push : 48 * push;
            if (action == "attack" || action == "charge")
                wing -= 29 * push;
            Turn(side + "Wing", tilt / 2, twist * mirror, mirror * wing);
            Turn(side + "Outer", step * 24, mirror * step * 10, mirror * wing / 2);
            Turn(side + "RearLeg", -step * 47 - sink * 117);
            Turn(side + "RearShin", Mathf.Max(0, step) * 39 + sink * 203);
        }
    }
}
}
