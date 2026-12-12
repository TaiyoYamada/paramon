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
        public Vector3 RightHandTip;
        public readonly List<Surface> Surfaces = new List<Surface>();
    }

    sealed class Surface
    {
        public int Joint;
        public Mesh Mesh;
        public int MaterialIndex;
        public Vector3 Lowest;
        public Vector3[] PawVertices;
    }

    sealed class Leg
    {
        public Transform Thigh;
        public Transform Shin;
        public Transform Foot;
        public Vector3 Sole;
        public Vector3 Contact;
        public Vector3 Rest;
        public Vector3 Upper;
        public Vector3 Lower;
        public Vector3 Bend;
        public float Reach;
        public Vector3 Target;
        public float Floor;
        public List<Vector3[]> PawSurfaces;
        public Quaternion FootRotation;
    }

    static readonly Geometry[] geometry = new Geometry[11];
    public const int Styles = 5;
    static Material[,] palette;
    readonly Dictionary<string, Transform> joints = new Dictionary<string, Transform>();
    Leg[] legs;
    Vector3 pelvis;
    int species;
    static readonly string[] sides = { "Left", "Right" };
    static readonly(string Root, string Upper, string Lower)[] lids = {
        ("LeftLid", "LeftLidUpper", "LeftLidLower"),
        ("RightLid", "RightLidUpper", "RightLidLower"),
    };
    // 相手選択の会場カードに翼端が重ならない位置に立たせる。
    internal float DisplayOffset => species switch {
        3 => .23f,
        7 => .36f,
        8 => -.14f,
        _ => .58f
    };
    internal float DisplayYaw => species == 8 ? 235 : 227;
    internal bool Airborne => species == 7 || species == 8 || species == 10;
    bool FourLegged => species == 2 || species == 6 || species == 7;

    public static ActorModel Create(Transform parent, int model, int[] outfit)
    {
        var actor = new GameObject("Actor " + model).AddComponent<ActorModel>();
        actor.transform.SetParent(parent, false);
        actor.species = model == 0 ? 0 : 1 + (model - 1) / Styles;
        int style = model == 0 ? 0 : (model - 1) % Styles;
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
            var material = palette[surface.MaterialIndex, style];
            var part = new GameObject(material.name);
            part.transform.SetParent(nodes[surface.Joint], false);
            part.AddComponent<MeshFilter>().sharedMesh = surface.Mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        if (!actor.Airborne)
            actor.PrepareLegs();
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
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "PM02")
            throw new InvalidDataException("ParamonActors/" + source.name);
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
        const int stone = 7, slate = 8, visor = 29;
        var strata = first ? Resources.Load<Texture2D>("rock_face_diff_1k") : null;
        if (first)
            palette = new Material[colors, Styles];
        for (int i = 0; i < colors; i++)
        {
            float metallic = reader.ReadSingle();
            float gloss = reader.ReadSingle();
            float emission = reader.ReadSingle();
            Color32 primary = default;
            for (int style = 0; style < Styles; style++)
            {
                var color = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);
                if (!first)
                    continue;
                if (style == 0)
                    primary = color;
                else if (color.Equals(primary))
                {
                    palette[i, style] = palette[i, 0];
                    continue;
                }
                var material = new Material(shader) { name = "Surface " + i, color = color };
                material.SetTexture("_ParamonActorNoise", SurfaceNoise.Texture);
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Glossiness", gloss);
                material.SetColor("_EmissionColor", (Color)color * emission);
                if (i == visor)
                    material.SetFloat("_Visor", 1);
                if (i == stone || i == slate)
                    material.SetTexture("_Strata", strata);
                palette[i, style] = material;
            }
        }

        int surfaces = reader.ReadUInt16();
        for (int i = 0; i < surfaces; i++)
        {
            int joint = reader.ReadUInt16();
            int material = reader.ReadUInt16();
            int points = reader.ReadUInt16();
            int indices = (int)reader.ReadUInt32();
            string name = shape.Names[joint];
            byte finish = 0;
            // 同じ色でも衣装の布、岩、皮膚では表面の凹凸が異なる。
            const int porcelain = 0, carbon = 1, black = 2, aluminum = 3, orange = 4, firstIris = 21;
            if (species == 0)
            {
                if (material == carbon && (name == "Body" || name.EndsWith("Arm") || name.EndsWith("Leg")))
                    finish = 128;
                else if ((name.StartsWith("Wear21") && material == black) ||
                         (name.StartsWith("Wear31") && material == carbon) ||
                         (name.StartsWith("Wear32Knee") && material == carbon))
                    finish = 255;
                else if (((name.StartsWith("Wear01") || name.StartsWith("Wear21") ||
                           name.StartsWith("Wear32")) &&
                          (material == carbon || material == orange)) ||
                         (name.StartsWith("Wear31") && material == orange) ||
                         (name.StartsWith("Wear41") && material == porcelain))
                    finish = 128;
            }
            else if (species == 1 && (material == stone || (material == slate && name != "Head")))
                finish = 32;
            else if (species >= 3 && species != 5 && material > black && material < firstIris &&
                     material != aluminum && name != "ScreenLenses")
            {
                const int ruby = 10, moss = 12, leaf = 13;
                bool scales =
                    (species == 3 && material == ruby && !name.EndsWith("Wing") && !name.EndsWith("Outer")) ||
                    (species == 9 && (material == moss || material == leaf));
                finish = scales ? (byte)80 : (byte)64;
            }
            var vertices = new Vector3[points];
            var normals = new Vector3[points];
            var tangents = new Vector4[points];
            var colors32 = new Color32[points];
            var triangles = new int[indices];
            for (int k = 0; k < points; k++)
            {
                vertices[k] = ReadPoint(reader);
                normals[k] = new Vector3(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) / 32767;
                // UVを持たないメッシュでも、凹凸の法線をStandardの接空間に戻せるようにする。
                var normal = normals[k].normalized;
                if (normal.y < -.9999f)
                    tangents[k] = new Vector4(1, 0, 0, 1);
                else
                {
                    float slope = normal.x / (1 + normal.y);
                    tangents[k] = new Vector4(1 - normal.x * slope, -normal.x, -normal.z * slope, 1);
                }
                colors32[k] = new Color32(finish, reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            }
            for (int k = 0; k < indices; k++)
                triangles[k] = reader.ReadUInt16();
            if (name == "RightForearm")
            {
                foreach (var point in vertices)
                    if (point.sqrMagnitude > shape.RightHandTip.sqrMagnitude)
                        shape.RightHandTip = point;
            }
            var lowest = Vector3.zero;
            if (name.EndsWith("Foot") || name.EndsWith("Shin") || name.StartsWith("Base4") ||
                name.StartsWith("Wear4"))
            {
                lowest.y = float.PositiveInfinity;
                foreach (var vertex in vertices)
                    lowest.y = Mathf.Min(lowest.y, vertex.y);
                int bottomCount = 0;
                foreach (var vertex in vertices)
                    if (vertex.y <= lowest.y + .009f)
                    {
                        lowest.x += vertex.x;
                        lowest.z += vertex.z;
                        bottomCount++;
                    }
                lowest.x /= bottomCount;
                lowest.z /= bottomCount;
            }
            var mesh = new Mesh { name = shape.Names[joint], vertices = vertices, normals = normals,
                                  tangents = tangents,       colors32 = colors32, triangles = triangles };
            mesh.UploadMeshData(true);
            shape.Surfaces.Add(
                new Surface { Joint = joint, Mesh = mesh, MaterialIndex = material, Lowest = lowest,
                              PawVertices = (species == 2 || species == 6) && name.EndsWith("Shin") ? vertices
                                                                                                    : null });
        }
        return shape;
    }

    void PrepareLegs()
    {
        var shape = geometry[species];
        legs = new Leg[FourLegged ? 4 : 2];
        for (int i = 0; i < legs.Length; i++)
        {
            string side = sides[i % 2];
            bool rear = i >= 2;
            var thigh = joints[side + (rear ? "RearLeg" : "Leg")];
            var shin = joints[side + (rear ? "RearShin" : "Shin")];
            var foot = FourLegged ? shin : joints[side + "Foot"];
            var sole = new Vector3(0, float.PositiveInfinity, 0);
            var pawSurfaces = FourLegged ? new List<Vector3[]>() : null;
            foreach (var surface in shape.Surfaces)
            {
                var node = joints[shape.Names[surface.Joint]];
                if (!node.gameObject.activeSelf || (node != foot && node.parent != foot))
                    continue;
                var point = node == foot ? surface.Lowest : node.localPosition + surface.Lowest;
                if (point.y < sole.y)
                    sole = point;
                if (surface.PawVertices != null)
                    pawSurfaces.Add(surface.PawVertices);
            }

            var upper = shin.localPosition;
            var lower = FourLegged ? sole : foot.localPosition;
            var bend = FourLegged ? Vector3.ProjectOnPlane(upper, upper + lower).normalized
                                  : new Vector3(i == 0 ? -.18f : .18f, 0, 1);
            legs[i] = new Leg { Thigh = thigh,
                                Shin = shin,
                                Foot = foot,
                                Sole = sole,
                                Contact = sole,
                                Rest = thigh.localPosition + upper + lower,
                                Upper = upper,
                                Lower = lower,
                                PawSurfaces = pawSurfaces,
                                Bend = bend,
                                Reach = upper.magnitude + lower.magnitude - .004f };
            pelvis += thigh.localPosition / legs.Length;
        }
    }

    internal bool TryMeleeLimb(out Vector3 shoulder, out Vector3 tip)
    {
        if (joints.TryGetValue("RightForearm", out var forearm))
        {
            shoulder = joints["RightArm"].position;
            tip = forearm.TransformPoint(geometry[species].RightHandTip);
            return true;
        }
        shoulder = tip = default;
        return false;
    }

    public Vector4 FootContact(int index)
    {
        if (Airborne || index >= legs.Length)
            return Vector4.zero;
        var leg = legs[index];
        var sole = leg.Foot.TransformPoint(leg.Sole);
        float height = leg.Foot.TransformPoint(leg.Contact).y;
        return new Vector4(sole.x, sole.z, Mathf.Clamp01(1 - height * 6), 0);
    }

    void GroundLegs(Transform body, float cycle, float pace, float stagger)
    {
        var rotation = body.localRotation;
        var position = body.localPosition;
        for (int i = 0; i < legs.Length; i++)
        {
            var leg = legs[i];
            float mirror = i % 2 == 0 ? -1 : 1;
            float step = Mathf.Repeat(cycle + (i == 1 || i == 2 ? .5f : 0), 1);
            bool supporting = step < .58f;
            float swing = Mathf.Clamp01((step - .58f) / .42f);
            float travel = supporting ? 1 - step / .29f : Mathf.SmoothStep(-1, 1, swing);
            leg.FootRotation = Quaternion.Euler(0, mirror * 9, 0);
            var target = leg.Rest;
            target.x += mirror * (FourLegged ? .012f : .028f);
            target.z += travel * pace + mirror * stagger;
            target.y = Mathf.Abs(pace) * .6f * Mathf.Sin(Mathf.PI * swing);
            leg.Floor = target.y;
            if (!FourLegged)
                target.y -= leg.Sole.y;
            leg.Target = target;
        }

        var inverseBody = Quaternion.Inverse(rotation);
        int passes = FourLegged ? 3 : 1;
        for (int pass = 0; pass < passes; pass++)
        {
            var supported = position;
            foreach (var leg in legs)
            {
                var difference = position + rotation * leg.Thigh.localPosition - leg.Target;
                float horizontal = difference.x * difference.x + difference.z * difference.z;
                float vertical = Mathf.Sqrt(Mathf.Max(0, leg.Reach * leg.Reach - horizontal));
                supported.y = Mathf.Min(supported.y, position.y - difference.y + vertical);
            }
            body.localPosition = supported;

            float deepest = 0;
            float largestCorrection = 0;
            foreach (var leg in legs)
            {
                // 上体をひねっても靴底が浮かないよう、足首を決めてから膝を曲げる。
                var reach = inverseBody * (leg.Target - supported) - leg.Thigh.localPosition;
                float distance = reach.magnitude;
                var axis = reach / distance;
                var bend = Vector3.ProjectOnPlane(inverseBody * leg.Bend, axis).normalized;
                float along =
                    (leg.Upper.sqrMagnitude - leg.Lower.sqrMagnitude + distance * distance) / (2 * distance);
                float offset = Mathf.Sqrt(Mathf.Max(0, leg.Upper.sqrMagnitude - along * along));
                var knee = axis * along + bend * offset;
                var thighRotation = Quaternion.FromToRotation(leg.Upper, knee);
                var shinRotation = Quaternion.FromToRotation(leg.Lower, reach - knee);
                leg.Thigh.localRotation = thighRotation;
                leg.Shin.localRotation = Quaternion.Inverse(thighRotation) * shinRotation;
                if (!FourLegged)
                {
                    leg.Foot.localRotation = Quaternion.Inverse(rotation * shinRotation) * leg.FootRotation;
                    continue;
                }

                // 四足の指はすねと一緒に傾くため、曲げた後の頂点を地面に合わせる。
                var up = Quaternion.Inverse(rotation * shinRotation) * Vector3.up;
                float lowest = float.PositiveInfinity;
                foreach (var vertices in leg.PawSurfaces)
                    foreach (var vertex in vertices)
                    {
                        float height = Vector3.Dot(vertex, up);
                        if (height < lowest)
                        {
                            lowest = height;
                            leg.Contact = vertex;
                        }
                    }
                float correction = leg.Floor - (leg.Target.y + lowest - Vector3.Dot(leg.Sole, up));
                var target = leg.Target;
                target.y += correction;
                leg.Target = target;
                deepest = Mathf.Max(deepest, correction);
                largestCorrection = Mathf.Max(largestCorrection, Mathf.Abs(correction));
            }
            if (pass == passes - 1 || largestCorrection < .001f)
            {
                body.localPosition = supported + Vector3.up * deepest;
                break;
            }
        }
    }

    void Turn(string name, float pitch = 0, float yaw = 0, float roll = 0)
    {
        if (joints.TryGetValue(name, out var joint))
            joint.localRotation = Quaternion.Euler(pitch, yaw, roll);
    }

    public void Pose(string action, float phase, float jolt = 0, float dodgeSide = 1,
                     float reactionAge = float.PositiveInfinity)
    {
        bool running = action == "run" || action == "approach" || action == "retreat" || action == "dodge";
        phase = Mathf.Max(0, phase);
        float breath = Mathf.Sin(phase * 4);
        float speed = species == 1 ? 11 : species == 2 || species == 6 ? 20 : 15;
        float gait = Mathf.Sin(phase * speed);
        float stride = running ? gait : 0;
        float push = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .48f));
        float recoil = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .28f));
        float sink = 0, tilt = 0, twist = 0, look = -3, arms = -7, guard = -12, spread = 9;
        float headYaw = 0, lean = 0, wave = 0, waveBend = 0;
        float hip = 0, victory = 0;
        float weightX = 0, weightZ = 0, handLead = 0, handCurl = 0, handYaw = 0;
        float pace = 0;
        float headRoll = 0, earTwitch = 0;
        bool home = action == "home";
        switch (action)
        {
        case "home":
            float beat = Mathf.Repeat(phase, 8.2f);
            float curious = Mathf.SmoothStep(1, 0, Mathf.Abs(beat - 2.8f) / .96f);
            float eyeContact = Mathf.SmoothStep(1, 0, Mathf.Abs(beat - 5.7f) / .85f);
            float lift = reactionAge < .91f ? Mathf.Sin(Mathf.PI * reactionAge / .91f) : 0;
            wave = Mathf.SmoothStep(0, 1, lift * 1.25f);
            if (wave > 0)
                waveBend = 24 + 24 * Mathf.Sin(reactionAge * 24);
            weightX = .037f + .014f * lift;
            weightZ = -.027f;
            sink = .002f + .038f * lift;
            tilt = 2;
            lean = 1.6f - 6 * lift;
            twist = -5 - 9 * lift;
            look = 5 + 2 * curious - 10 * lift;
            headYaw = 13 - 9 * curious + 7 * eyeContact + 9 * lift;
            headRoll = -7 * curious + 3 * lift;
            earTwitch = Mathf.SmoothStep(1, 0, Mathf.Abs(beat - 2.36f) / .125f);
            arms = 1 - 9 * lift;
            guard = -13;
            spread = 5 + 9 * lift;
            hip = .44f * (1 - wave);
            break;
        case "dress":
            float nod = reactionAge < .6f ? Mathf.Sin(Mathf.PI * reactionAge / .6f) : 0;
            look = -2 + 8 * nod;
            arms = 2;
            guard = -6;
            spread = 18;
            break;
        case "award":
            twist = 8;
            victory = Mathf.SmoothStep(0, 1, (phase - .12f) / .42f);
            look = -7 - 10 * victory;
            headYaw = -5;
            hip = 1;
            spread = 9;
            break;
        case "tryAgain":
            float recover = Mathf.SmoothStep(0, 1, (phase - .45f) / 1.4f);
            look = Mathf.Lerp(22, -5, recover) + breath * 2;
            headYaw = -12 * (1 - recover);
            hip = recover * .84f;
            spread = 6;
            break;
        case "draw":
            float shrug = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / 1.2f));
            look = -3 + breath * 2;
            headYaw = 12 * shrug;
            arms = -19 * shrug;
            spread = 6 + 19 * shrug;
            guard = -30 * shrug;
            break;
        case "run":
        case "approach":
            tilt = 14;
            weightZ = .045f;
            pace = FourLegged ? .16f : .19f;
            break;
        case "retreat":
            tilt = -11;
            weightZ = -.045f;
            pace = -.13f;
            break;
        case "dodge":
            float lunge = Mathf.SmoothStep(0, 1, (phase + .02f) / .085f) *
                          (1 - Mathf.SmoothStep(0, 1, (phase - .115f) / .18f));
            twist = 27 * lunge * dodgeSide;
            tilt = 24 * lunge;
            arms = 27 * lunge;
            guard = -15 - 47 * lunge;
            spread = 12 + 15 * lunge;
            lean = -23 * lunge * dodgeSide;
            sink = .137f * lunge;
            weightX = .115f * lunge * dodgeSide;
            pace = -.11f;
            break;
        case "charge":
            float gather = Mathf.SmoothStep(0, 1, phase / .26f);
            sink = .095f * gather;
            tilt = 12 * gather;
            arms = -13 - gather * (14 + 4 * breath);
            guard = -16 - 53 * gather;
            spread = 7 + 9 * gather;
            weightZ = -.038f * gather;
            look = 7 * gather;
            break;
        case "attack":
        case "shoot":
        case "projectile":
            float release = 1 - Mathf.SmoothStep(0, 1, (phase - .035f) / .29f);
            arms = -26 - 17 * release;
            twist = -16 * release;
            spread = 10 + 8 * release;
            handLead = 20 + 28 * release;
            handCurl = 28 * recoil;
            tilt = -13 * recoil + 6 * (1 - release);
            weightZ = -.057f * recoil;
            break;
        case "ability":
            float burst =
                Mathf.SmoothStep(0, 1, phase / .13f) * (1 - Mathf.SmoothStep(0, 1, (phase - .21f) / .46f));
            sink = .075f * burst;
            tilt = species == 1 || species == 9 ? 19 * burst : -12 * burst;
            twist = FourLegged ? -16 * burst : -8 * burst;
            spread = 9 + 35 * burst;
            arms = -7 - 63 * burst;
            weightZ = .075f * burst;
            break;
        case "melee":
            // 命中と同じフレームで拳を伸ばし、そこから構えに戻す。
            float punch = 1 - Mathf.SmoothStep(0, 1, (phase - .045f) / .30f);
            arms = -9 - 17 * punch;
            handLead = 68 * punch;
            handYaw = -17 * punch;
            guard = -22;
            handCurl = -29 * punch;
            twist = -29 * punch;
            tilt = 21 * punch;
            weightX = -.038f * punch;
            weightZ = .12f * punch;
            sink = .077f * punch;
            look = -5 - 4 * punch;
            break;
        case "guard":
            float brace = .65f + .35f * Mathf.SmoothStep(0, 1, phase / .09f);
            sink = .12f * brace;
            arms = -42 * brace;
            guard = -86 * brace;
            tilt = 12 * brace;
            spread = 3 * brace;
            weightZ = -.04f * brace;
            break;
        case "heal":
        case "recover":
            float fold = Mathf.SmoothStep(0, 1, phase / .22f);
            sink = fold * (.13f + .015f * breath);
            tilt = 24 * fold;
            look = 12 * fold;
            twist = -7 * fold;
            arms = -7 - 19 * fold;
            guard = -12 - 53 * fold;
            handLead = 16 * fold;
            spread = 8 + 5 * fold;
            weightX = .059f * fold;
            weightZ = -.039f * fold;
            break;
        case "refill":
        case "recharge":
            float drawIn = Mathf.SmoothStep(0, 1, phase / .18f);
            sink = .049f * drawIn;
            spread = 9 + 22 * drawIn;
            look = -16 * drawIn - 4 * breath;
            arms = -9 - 13 * drawIn;
            guard = -12 - 34 * drawIn;
            tilt = -7 * drawIn;
            break;
        case "win":
            arms = -121 + 14 * breath;
            spread = 25;
            look = -19;
            sink = -.023f * Mathf.Abs(gait);
            break;
        case "lose":
            sink = .22f * Mathf.Clamp01(phase * 4);
            tilt = 18;
            look = 18;
            spread = 8;
            break;
        }

        // 同時に当たった場合も、振り出した腕やガードの構えを残して反動を重ねる。
        if (jolt > 0)
        {
            float kick = jolt * (action == "guard"                         ? .34f
                                 : action == "melee" || action == "attack" ? .48f
                                                                           : 1);
            tilt -= 20 * kick;
            twist -= 12 * kick;
            spread += 20 * kick;
            sink += .057f * kick;
            weightZ -= .076f * kick;
            lean += 9 * kick;
            look -= 16 * kick;
        }

        var body = joints["Body"];
        if (FourLegged)
        {
            tilt *= .58f;
            twist *= .47f;
            lean *= .6f;
            sink *= .66f;
        }
        Turn("Body", tilt, twist, lean + stride * 4);
        var weight = new Vector3(weightX, -.033f - sink + .008f * breath, weightZ);
        if (Airborne)
            body.localPosition = new Vector3(weightX, .085f + .043f * breath - sink * .18f, weightZ);
        else
        {
            body.localPosition = weight + pelvis - body.localRotation * pelvis;
            float stagger = FourLegged ? .015f : home ? -.158f : action == "dress" ? 0 : .10f;
            GroundLegs(body, phase * speed / (2 * Mathf.PI), pace * Mathf.SmoothStep(0, 1, phase / .12f),
                       stagger);
        }
        Turn("Head", look - tilt * .54f, headYaw - twist * .55f, headRoll - stride * 5 - lean * .45f);
        if (species == 0)
        {
            float blinkTime = Mathf.Repeat(phase, 7.3f);
            float distance = Mathf.Min(Mathf.Abs(blinkTime - 3.18f), Mathf.Abs(blinkTime - 6.58f));
            float blink = Mathf.SmoothStep(1, 0, distance / .083f);
            float squint = jolt * .63f;
            float wink = home ? Mathf.SmoothStep(1, 0, Mathf.Abs(reactionAge - .44f) / .145f) : 0;
            float opening = 1 - .9f * Mathf.Max(blink, squint);
            joints["LeftEye"].localScale = new Vector3(1, opening, 1);
            joints["RightEye"].localScale = new Vector3(1, opening * (1 - wink * .9f), 1);
        }
        else if (species == 4 || species == 5 || species == 10)
        {
            bool blinkAction = species == 4   ? action == "guard"
                               : species == 5 ? action == "refill" || action == "recharge"
                                              : action == "dodge";
            float center = species == 4 ? .16f : species == 5 ? .19f : .10f;
            float blink = blinkAction ? Mathf.SmoothStep(1, 0, Mathf.Abs(phase - center) / .095f) : 0;
            if (action == "idle")
            {
                float period = species == 4 ? 4.12f : species == 5 ? 4.35f : 4.58f;
                float idleCenter = species == 4 ? 1.70f : species == 5 ? 1.80f : 1.90f;
                float time = Mathf.Repeat(phase, period);
                blink = Mathf.SmoothStep(1, 0, Mathf.Abs(time - idleCenter) / .095f);
            }
            float closed = Mathf.Max(blink, Mathf.Clamp01(jolt) * .57f);
            if (species == 5)
            {
                var lenses = joints["ScreenLenses"];
                var screenRest = joints["ScreenRest"];
                const float lineThreshold = .70f;
                bool sleeping = closed >= lineThreshold;
                if (lenses.gameObject.activeSelf == sleeping)
                    lenses.gameObject.SetActive(!sleeping);
                if (screenRest.gameObject.activeSelf != sleeping)
                    screenRest.gameObject.SetActive(sleeping);
                if (sleeping)
                    screenRest.localPosition = new Vector3(0, .081f, .267f);
                else
                {
                    float squeeze = closed / lineThreshold;
                    lenses.localScale = new Vector3(1, Mathf.Lerp(1, .19f, squeeze * squeeze), 1);
                }
            }
            else
            {
                foreach (var names in lids)
                {
                    var lid = joints[names.Root];
                    var upper = joints[names.Upper];
                    var lower = joints[names.Lower];
                    bool showing = closed > .02f;
                    if (lid.gameObject.activeSelf != showing)
                        lid.gameObject.SetActive(showing);
                    if (!showing)
                        continue;
                    // 書き出した球面を拡大し、まぶただけを眼球の周りで回す。
                    lid.localScale =
                        species == 4 ? new Vector3(13.4f, 14.8f, 12.6f) : new Vector3(25.8f, 24.2f, 23.4f);
                    float opening = 1 - closed;
                    upper.localRotation = Quaternion.Euler(-84 * opening, 0, 0);
                    lower.localRotation = Quaternion.Euler((species == 4 ? 88 : 99) * opening, 0, 0);
                }
            }
        }
        float wag = home ? -48 + 15 * Mathf.Sin(phase * 3.1f) - 16 * wave : stride * 28 + breath * 8;
        Turn("Tail", -5 * breath + tilt / 3, wag);
        float gape = action == "ability"                       ? 36 * push
                     : action == "melee" || action == "attack" ? 22 * push
                                                               : 2;
        Turn("Jaw", gape + breath * 3);
        float mass = species == 1 || species == 9 ? .81f : species == 6 ? .37f : 1;
        for (int i = 0; i < 2; i++)
        {
            string side = sides[i];
            float mirror = i == 0 ? -1 : 1;
            float step = stride * mirror;
            float earRoll = home ? (i == 0 ? 12 : 5) * earTwitch : 7 * recoil;
            Turn(side + "Ear", -4 * breath - tilt / 5, 0, mirror * (3 * breath + earRoll));
            if (Airborne)
            {
                Turn(side + "Leg", step * 13 - sink * 28);
                Turn(side + "Shin", Mathf.Max(0, -step) * 15 + sink * 44);
                Turn(side + "Foot", -Mathf.Max(0, -step) * 8 - sink * 25);
                Turn(side + "RearLeg", -step * 13 - sink * 24);
                Turn(side + "RearShin", Mathf.Max(0, step) * 14 + sink * 41);
            }
            float strike = i == 1 ? handLead : 0;
            float salute = i == 1 ? wave : 0;
            float handOnHip = i == 1 ? hip : 0;
            float fist = i == 0 ? victory : 0;
            Turn(side + "Arm", mass * (-step * 32 + arms - strike) - 81 * salute - handOnHip * 7 - fist * 111,
                 i == 1 ? handYaw : 0, mirror * (spread + 11 * salute + handOnHip * 20 + fist * 9));
            Turn(side + "Forearm",
                 mass * (-Mathf.Abs(step) * 28 + guard - (i == 1 ? handCurl : 0)) - waveBend * salute -
                     handOnHip * 9 - fist * 36,
                 mirror * guard * .34f, -mirror * handOnHip * 65);
            float wing = running ? gait * 28 : breath * (species == 6 ? 19 : 12);
            if (action == "ability")
                wing += species == 7 ? -35 * push : 48 * push;
            if (action == "attack" || action == "charge")
                wing -= 29 * push;
            Turn(side + "Wing", tilt / 2, twist * mirror, mirror * wing);
            if (species == 3)
            {
                // ドラゴンの内翼と外翼は、翼膜を共有する折り目の両端を動かさずに畳む。
                var axis = new Vector3(mirror * .131f, .708f, 0).normalized;
                joints[side + "Outer"].localRotation = Quaternion.AngleAxis(mirror * (wing * .65f + 9), axis);
            }
            else
                Turn(side + "Outer", step * 24, mirror * step * 10, mirror * wing / 2);
        }
    }
}
}
