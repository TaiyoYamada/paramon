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
        public float GroundRadius;
        public float Height;
        public float Clearance = float.MaxValue;
        public readonly List<Surface> Surfaces = new List<Surface>();
    }

    sealed class Surface
    {
        public int Joint;
        public Mesh Mesh;
        public int MaterialIndex;
        public int[] Bones;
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

    internal const int TrainingTarget = 31;
    static readonly Geometry[] geometry = new Geometry[TrainingTarget + 1];
    static Material[] palette;
    static Material[] courierPalette;
    static Material[] targetPalette;

    static Material[] PaletteFor(int species) => species == 0                ? courierPalette
                                                 : species == TrainingTarget ? targetPalette
                                                                             : palette;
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
    // コオリウオの尾びれは、体を反らせたときに直立姿勢より外に出る。
    internal float GroundRadius => geometry[species].GroundRadius + (species == 7 ? .35f : 0);
    internal float Height => geometry[species].Height;
    internal float Clearance => geometry[species].Clearance;
    internal float InspectionYaw => species switch { 2 or 7 or 9 or
                                                     20 => 234,
                                                     3 or 8 or 13 or
                                                     18 => 201,
                                                     _ => 211 };
    internal float BattleYaw => species == 23 ? -36 : 0;
    internal float DisplayYaw => species == 8 ? 235 : 227;
    internal float ContactSpace => species switch {
        20 => 2.04f,
        2 or
        17 => 1.87f,
        3 or 7 or 9 or
        26 => 1.65f,
        0 or 4 or 5 or 15 or 27 or
        28 => 1.14f,
        _ => 1.41f
    };
    internal float ChestDepth => .37f + (ContactSpace - 1.14f) * .68f;
    internal bool Airborne => species == 7 || species == 8 || species == 10 || (species >= 11 && !FourLegged);
    bool FourLegged => species is 2 or 6 or 7 or 11 or 14 or 17 or 26;

    public static ActorModel Create(Transform parent, int model, int[] outfit)
    {
        var actor = new GameObject("Actor " + model).AddComponent<ActorModel>();
        actor.transform.SetParent(parent, false);
        actor.species = model;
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
            // 素体の布は残し、衣装の表に飛び出す肩と太ももの装甲を外す。
            if (model == 0 && outfit != null)
            {
                string joint = shape.Names[surface.Joint];
                if (outfit.Length > 2 && outfit[2] == 1 && joint.EndsWith("Arm"))
                    continue;
                if (outfit.Length > 3 && outfit[3] == 2 && joint.EndsWith("Leg"))
                    continue;
            }
            var material = PaletteFor(model)[surface.MaterialIndex];
            var part = new GameObject(material.name);
            part.transform.SetParent(nodes[surface.Joint], false);
            if (surface.Bones != null)
            {
                var skin = part.AddComponent<SkinnedMeshRenderer>();
                skin.bones = System.Array.ConvertAll(surface.Bones, index => nodes[index]);
                skin.sharedMesh = surface.Mesh;
                skin.sharedMaterial = material;
                skin.localBounds = new Bounds(Vector3.up, new Vector3(2.8f, 2.6f, 2.8f));
                continue;
            }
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
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "PM03")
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
        // PM03の共有パレットは変えず、配達屋の肌・髪・上着だけに別の塗色を使う。
        // 相手を先に表示した場合も、同じ色番号の相手の材質は変更しない。
        var colorsForModel = PaletteFor(species);
        bool first = colorsForModel == null;
        const int aluminumIndex = 3, stone = 7, slate = 8, visor = 29;
        var strata = first ? Resources.Load<Texture2D>("rock_face_diff_1k") : null;
        var relief = first && species != 0 ? Resources.Load<Texture2D>("RivalRelief") : null;
        if (first)
        {
            colorsForModel = new Material[colors];
            if (species == 0)
                courierPalette = colorsForModel;
            else if (species == TrainingTarget)
                targetPalette = colorsForModel;
            else
                palette = colorsForModel;
        }
        for (int i = 0; i < colors; i++)
        {
            float metallic = reader.ReadSingle();
            float gloss = reader.ReadSingle();
            float emission = reader.ReadSingle();
            var color = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);
            if (!first)
                continue;
            var material = new Material(shader) { name = "Surface " + i, color = color };
            material.SetTexture("_ParamonActorNoise", SurfaceNoise.Texture);
            if (relief != null)
                material.SetTexture("_RivalRelief", relief);
            if (i == 0)
            {
                // 白い外装は鏡面の金属と光沢の幅が異なる。
                metallic = .065f;
                gloss = .61f;
            }
            if (species == 0 && emission == 0 && i != aluminumIndex)
            {
                const int blueCoating = 18;
                if (i == blueCoating)
                    material.color = new Color32(47, 82, 112, 255);
                material.SetFloat("_CourierFill", .14f);
            }
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", gloss);
            material.SetColor("_EmissionColor", (Color)color * emission);
            if (i == visor)
                material.SetFloat("_Visor", 1);
            if (i == stone || i == slate)
                material.SetTexture("_Strata", strata);
            colorsForModel[i] = material;
        }

        int surfaces = reader.ReadUInt16();
        for (int i = 0; i < surfaces; i++)
        {
            int joint = reader.ReadUInt16();
            int material = reader.ReadUInt16();
            int points = reader.ReadUInt16();
            int indices = (int)reader.ReadUInt32();
            string name = shape.Names[joint];
            bool sleeve = name.EndsWith("Sleeve");
            bool trouser = name.EndsWith("Trouser");
            byte finish = 0;
            // 同じ色でも衣装の布、岩、皮膚では表面の凹凸が異なる。
            const int porcelain = 0, carbon = 1, black = 2, aluminum = 3, orange = 4, amber = 5,
                      firstIris = 21;
            if (species == 0)
            {
                if (name.EndsWith("Eye") && material == amber)
                    finish = 8;
                else if (name == "Base2Scarf")
                    finish = 207;
                else if (material == carbon && (sleeve || trouser || name == "Body" || name.EndsWith("Arm") ||
                                                name.EndsWith("Leg")))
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
            // 下位3ビットに彫り模様を格納。素材パレットを共有したまま描画数を増やさない。
            if (species > 0 && species < TrainingTarget && material < firstIris && material != black &&
                !name.Contains("Lid") && !name.StartsWith("Screen") &&
                (material != porcelain || name != "Head" || species is 5 or 8 or 26))
            {
                int engraving = species switch { 1 or 2 or 5 or 6 or 11 or 14 or 21 or 22 or 23 or
                                                 24 => 1,
                                                 3 or 9 or 16 or 17 or
                                                 20 => 2,
                                                 4 or 8 or 15 or 18 or 25 or 26 or 27 or
                                                 30 => 3,
                                                 _ => 4 };
                finish |= (byte)engraving;
            }
            // 目の周囲は広い色面で表情を読みやすくし、彫りは胴・翼・装甲に残す。
            if ((species is 2 or 3 or 16) && (name is "Head" or "Jaw"))
                finish = 0;
            Vector3 center = Vector3.zero;
            for (int parent = joint; parent >= 0; parent = shape.Parents[parent])
                center += shape.Pivots[parent];
            float radiusSquared = 0;
            var vertices = new Vector3[points];
            var normals = new Vector3[points];
            var tangents = new Vector4[points];
            var colors32 = new Color32[points];
            var triangles = new int[indices];
            for (int k = 0; k < points; k++)
            {
                vertices[k] = ReadPoint(reader);
                Vector3 point = center + vertices[k];
                shape.Height = Mathf.Max(shape.Height, point.y);
                shape.Clearance = Mathf.Min(shape.Clearance, point.y);
                radiusSquared = Mathf.Max(radiusSquared, point.x * point.x + point.z * point.z);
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
            shape.GroundRadius = Mathf.Max(shape.GroundRadius, Mathf.Sqrt(radiusSquared));
            var mesh = new Mesh { name = shape.Names[joint], vertices = vertices, normals = normals,
                                  tangents = tangents,       colors32 = colors32, triangles = triangles };
            int[] bones = null;
            if (sleeve || trouser)
            {
                string side = name.StartsWith("Left") ? "Left" : "Right";
                var chain = sleeve ? new[] { "Body", side + "Arm", side + "Forearm" }
                                   : new[] { "Body", side + "Leg", side + "Shin", side + "Foot" };
                bones = System.Array.ConvertAll(chain, key => System.Array.IndexOf(shape.Names, key));
                // PM03の関節位置は親からの差。新しい袖とパンツの頂点だけが胴体の座標で連続している。
                var pivots = new Vector3[bones.Length];
                for (int b = 1; b < bones.Length; b++)
                    pivots[b] = pivots[b - 1] + shape.Pivots[bones[b]];
                mesh.bindposes = System.Array.ConvertAll(pivots, point => Matrix4x4.Translate(-point));
                var weights = new BoneWeight[points];
                for (int k = 0; k < points; k++)
                {
                    float y = vertices[k].y;
                    int b = 1;
                    while (b + 1 < bones.Length && y < (pivots[b].y + pivots[b + 1].y) * .5f)
                        b++;
                    float band = b == 1 ? .105f : b == 3 ? .053f : .087f;
                    float w =
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(pivots[b].y + band, pivots[b].y - band, y));
                    bool lower = w > .5f;
                    weights[k] =
                        new BoneWeight { boneIndex0 = lower ? b : b - 1, weight0 = lower ? w : 1 - w,
                                         boneIndex1 = lower ? b - 1 : b, weight1 = lower ? 1 - w : w };
                }
                mesh.boneWeights = weights;
                mesh.SetUVs(2, vertices);
            }
            mesh.UploadMeshData(true);
            shape.Surfaces.Add(new Surface {
                Joint = joint, Mesh = mesh, Bones = bones, MaterialIndex = material, Lowest = lowest,
                PawVertices =
                    (species is 2 or 6 or 11 or 14 or 17 or 26) && name.EndsWith("Shin") ? vertices : null
            });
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

    // 原型の関節から、口の先・レンズ・ツノまでの距離。上下のあごが開くと起点も下がる。
    internal Vector3 AbilityOrigin => species switch {
        3 =>
            (joints["Head"].TransformPoint(0, .012f, .432f) + joints["Jaw"].TransformPoint(0, .051f, .331f)) *
            .5f,
        5 => joints["ScreenLenses"].TransformPoint(0, 0, .061f),
        18 => (joints["Head"].TransformPoint(0, -.09f, .31f) + joints["Jaw"].TransformPoint(0, .028f, .21f)) *
              .5f,
        26 => joints["Head"].TransformPoint(0, .64f, .42f),
        30 => joints["Body"].TransformPoint(0, .98f, .52f),
        _ => throw new System.InvalidOperationException()
    };

    internal bool TryMeleeLimb(out Vector3 shoulder, out Vector3 tip)
    {
        if (joints.TryGetValue("RightForearm", out var forearm))
        {
            shoulder = joints["RightArm"].position;
            tip = joints.TryGetValue("RightMuzzle", out var origin)
                      ? origin.position
                      : forearm.TransformPoint(geometry[species].RightHandTip);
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

    internal int RaisedFeet
    {
        get {
            if (Airborne)
                return 0;
            int raised = 0;
            for (int i = 0; i < legs.Length; i++)
                if (legs[i].Floor > .015f)
                    raised |= 1 << i;
            return raised;
        }
    }

    void GroundLegs(Transform body, float cycle, float pace, float stagger, float sidestep)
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
            float lift = Mathf.Sin(Mathf.PI * swing);
            // 遊脚の間だけつま先を送り、接地までに靴底を水平へ戻す。
            float rollOff = Mathf.Sin(2 * Mathf.PI * swing) * lift * lift;
            leg.FootRotation = Quaternion.Euler(63 * pace * rollOff, mirror * 9, -44 * sidestep * rollOff);
            var target = leg.Rest;
            target.x += mirror * (FourLegged ? .012f : .028f) + travel * sidestep;
            target.z += travel * pace + mirror * stagger;
            target.y = Mathf.Max(Mathf.Abs(pace), Mathf.Abs(sidestep)) * .6f * lift * lift;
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

    static float HomeGesture(float time, float start, float rise, float hold,
                             float release) => Mathf.SmoothStep(0, 1, (time - start) / rise) *
                                               Mathf.SmoothStep(1, 0, (time - start - rise - hold) / release);

    internal static float HomeClothTime(float phase) => phase * .79f + .15f * Mathf.Sin(phase * 1.17f) +
                                                        .18f * Mathf.Sin(phase * .49f);

    public void Pose(string action, float phase, float jolt = 0, float sideSign = 1,
                     float reactionAge = float.PositiveInfinity, float promptFocus = 0,
                     bool encourage = false, int outfitSlot = -1, float windup = 0, bool closeStrike = false,
                     float impactAge = float.PositiveInfinity)
    {
        if (species == TrainingTarget)
        {
            float hover = Mathf.Sin(phase * 2.7f);
            joints["Body"].localPosition = new Vector3(0, .085f + .034f * hover, -.13f * jolt);
            Turn("Body", -3 * jolt, 3 * Mathf.Sin(phase * 1.85f), hover * 2);
            Turn("Head", -11 * jolt);
            return;
        }
        bool running = action == "run" || action == "approach" || action == "retreat" || action == "dodge";
        phase = Mathf.Max(0, phase);
        bool heavy = species is 1 or 9 or 17 or 22;
        bool swimming = species is 7 or 13 or 16 or 20;
        float tempo = heavy ? 2.45f : FourLegged ? 4.9f : Airborne ? 3.25f : 3.7f;
        float breath = Mathf.Sin(phase * tempo);
        float speed = heavy ? 11 : species is 2 or 6 or 26 ? 20 : 15;
        float gait = Mathf.Sin(phase * speed);
        float launch = Mathf.SmoothStep(0, 1, phase / .15f);
        float stride = running ? gait * launch : 0;
        float push = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .48f));
        float recoil =
            Mathf.SmoothStep(0, 1, phase / .055f) * (1 - Mathf.SmoothStep(0, 1, (phase - .055f) / .20f));
        float followThrough = 0, wingTuck = 0;
        float breathScale = 1;
        float sink = 0, tilt = 0, twist = 0, look = -3, arms = -7, guard = -12, spread = 9;
        float headYaw = 0, lean = 0, wave = 0, waveSway = 0;
        float hip = 0, victory = 0;
        float weightX = 0, weightZ = 0, handLead = 0, handCurl = 0, handYaw = 0;
        float pace = 0, sidestep = 0;
        float headRoll = 0, earTwitch = 0;
        float homeBlink = 0, wink = 0, shoulder = 0, encouragement = 0;
        float antenna = 0, floatLift = 0, finSweep = 0;
        // 同じポーズにシークしても装飾の振れ幅が変わらないよう、補間状態を持たない。
        float echo = impactAge >= 0 && impactAge < .34f
                         ? Mathf.Sin(30 * impactAge) * Mathf.SmoothStep(1, 0, impactAge / .34f)
                         : 0;
        bool home = action == "home";
        bool idleCharacter = action is "idle" or "wait" or "inspect";

        // 予備動作の終点と攻撃の始点は同じ姿勢。動作を調整しても境目で拳が飛ばない。
        void ReachContact(bool melee, float amount)
        {
            bool robot = species == 0;
            handLead = Mathf.Lerp(handLead, melee ? 68 : robot ? 38 : 48, amount);
            handCurl = Mathf.Lerp(handCurl, melee ? -29 : 0, amount);
            handYaw = Mathf.Lerp(handYaw, melee ? -17 : robot ? -11 : 0, amount);
            twist = Mathf.Lerp(twist, melee ? -29 : robot ? -23 : -16, amount);
            tilt = Mathf.Lerp(tilt, melee ? 21 : robot ? 5 : 0, amount);
            look = Mathf.Lerp(look, melee ? -9 : robot ? 1 : 0, amount);
            weightX = Mathf.Lerp(weightX, melee ? -.038f : 0, amount);
            weightZ = Mathf.Lerp(weightZ, melee ? .12f : 0, amount);
            sink = Mathf.Lerp(sink, melee ? .077f : robot ? .045f : 0, amount);
            guard = Mathf.Lerp(guard, melee ? -22 : -12, amount);
            arms = Mathf.Lerp(arms, melee ? -26 : -43, amount);
            spread = Mathf.Lerp(spread, melee ? 9 : 18, amount);
        }

        switch (action)
        {
        case "idle":
        case "wait":
        case "inspect":
            bool inspecting = action == "inspect";
            float rest = Mathf.Repeat(phase, 5.7f + .13f * (species % 7));
            float focus = HomeGesture(rest, .52f, .21f, .42f, .49f);
            float shift = HomeGesture(rest, 2.31f, .49f, .38f, .74f);
            float settle = HomeGesture(rest, 3.02f, .21f, .14f, .48f);
            headYaw = (inspecting ? 14 : 6) * (focus - shift) + 2 * breath;
            look = -3 + 4 * shift - 5 * focus + 3 * settle;
            twist = -6 * shift + 2 * settle + 2 * breath;
            if (species == 0)
            {
                // 視線、センサー、肩の順に相手を追い、すぐ動ける構えで待つ。
                antenna = 15 * HomeGesture(rest, .42f, .085f, .1f, .19f) - 8 * settle;
                tilt = 5 + 3 * shift;
                sink = .039f + .016f * shift;
                weightX = .023f * breath - .041f * shift;
                guard = -46 - 5 * breath - 11 * focus;
                arms = -11 - 9 * shift;
                handLead = 12 + 6 * focus;
                shoulder = 4 * breath;
                twist -= 12;
            }
            else if (FourLegged && !Airborne)
            {
                // 四足は鼻先を下げ、肩に荷重を移してから耳を戻す。
                weightZ = .041f * shift;
                sink = .024f * shift;
                tilt = 7 * shift;
                look += 10 * shift - 4 * settle;
                followThrough = 12 * (settle - shift);
            }
            else if (heavy)
            {
                arms = 5 - 19 * shift;
                guard = -17 - 25 * shift;
                shoulder = 6 * focus;
                weightX = -.051f * shift;
                sink = .038f * shift;
                lean = 4 * shift;
            }
            else if (Airborne)
            {
                float drift = Mathf.Sin(phase * 1.69f);
                weightX = .054f * drift;
                lean = -5.5f * drift;
                headRoll = 7 * focus - 6 * settle;
                spread += 7 * shift;
                finSweep = 10 * settle - 7 * shift;
            }
            // 立ち姿だけでも次の技が想像できるよう、同じ体型にも固有のくせをつける。
            switch (species)
            {
            case 2: // 耳が先に立ち、首を小さくかしげる。
                earTwitch = 8 * HomeGesture(rest, .34f, .11f, .16f, .31f);
                headRoll += 9 * focus - 5 * settle;
                break;
            case 3: // 胸を張ってから、翼を軽くゆるめる。
                tilt -= 5 * focus;
                look += 5 * focus;
                finSweep += 8 * (focus - .5f * settle);
                headRoll += 4 * shift;
                break;
            case 5: // アンドロイドは左右を二段階に走査する。
            case 30:
                headYaw += 15 * HomeGesture(rest, .85f, .095f, .31f, .14f) -
                           21 * HomeGesture(rest, 1.37f, .13f, .26f, .18f);
                headRoll += 8 * shift;
                break;
            case 11: // 双ハサミを交互に構える。
            case 23:
                shoulder = 23 * (shift - focus);
                arms -= 12 * (shift + focus);
                spread += 14 * (focus + settle);
                break;
            case 12: // 傘や外套が水をかくタイミングに合わせて浮き上がる。
            case 19:
            case 27:
                float paddle = HomeGesture(Mathf.Repeat(phase, 1.84f), .12f, .24f, .06f, .97f);
                floatLift += .088f * paddle;
                spread += 21 * (1 - paddle);
                arms += 19 * paddle;
                break;
            case 16: // 首をかしげ、葉のフードをひと呼吸遅らせる。
                headRoll += 7 * (shift - focus);
                headYaw += 6 * focus;
                finSweep += 8 * (settle - shift);
                break;
            case 14:
            case 20:
                twist += 13 * Mathf.Sin(phase * 2.6f);
                headYaw -= 8 * Mathf.Sin(phase * 2.6f - .4f);
                break;
            case 24:
                twist += 24 * Mathf.Sin(phase * 5.3f);
                lean += 6 * Mathf.Sin(phase * 5.3f - .6f);
                break;
            case 28:
                float bounce = HomeGesture(Mathf.Repeat(phase, 1.9f), .16f, .29f, .015f, .31f);
                floatLift += .178f * bounce;
                spread += 18 * bounce;
                break;
            }
            break;
        case "home":
            float beat = Mathf.Repeat(phase, 23.8f);
            float wake = Mathf.SmoothStep(0, 1, (phase - .08f) / .69f);
            float scan = HomeGesture(beat, 1.89f, .31f, .44f, .68f);
            float followScan = HomeGesture(beat, 2.17f, .39f, .29f, .68f);
            float listen = HomeGesture(beat, 7.14f, .51f, .36f, .60f);
            float checkDeck = HomeGesture(beat, 13.28f, .66f, .36f, .77f);
            float straighten = HomeGesture(beat, 18.52f, .73f, .64f, 1.21f);
            float adjust = HomeGesture(beat, 4.72f, .65f, .42f, 1.02f) - .7f * straighten;
            float notice = HomeGesture(reactionAge, 0, .115f, .45f, .42f);
            float attention = Mathf.Max(notice, promptFocus);
            float idle = 1 - attention;
            float anticipation = encourage ? HomeGesture(reactionAge, 0, .13f, .02f, .16f) : 0;
            float nod = encourage ? HomeGesture(reactionAge, .27f, .115f, .015f, .20f) : 0;
            if (encourage)
                encouragement = HomeGesture(reactionAge, .08f, .26f, .22f, .47f);
            else
            {
                wave = HomeGesture(reactionAge, .07f, .25f, .34f, .37f);
                if (wave > 0)
                    waveSway = 13 * Mathf.Sin((reactionAge - .27f) * 17) *
                               HomeGesture(reactionAge, .16f, .13f, .30f, .22f);
                wink = HomeGesture(reactionAge, .31f, .075f, .035f, .155f);
            }

            breath = .81f * Mathf.Sin(phase * 2.31f) + .19f * Mathf.Sin(phase * 4.89f - .45f);
            breathScale = Mathf.Lerp(.35f, 1, wake) * (1 - .54f * encouragement);
            weightX = Mathf.Lerp(.012f, .063f, wake) + (.029f * adjust - .042f * listen) * idle +
                      .016f * wave - .040f * encouragement;
            weightZ = -.031f + (.016f * checkDeck + .020f * straighten) * idle - .028f * anticipation +
                      .072f * encouragement;
            sink = .003f + .034f * (1 - wake) + .017f * anticipation + .029f * encouragement -
                   .007f * straighten * idle;
            tilt = Mathf.Lerp(5, 1.5f, wake) + (3 * checkDeck - 3 * straighten) * idle +
                   9.5f * encouragement - 4 * anticipation;
            lean = 3.8f + (3 * adjust + 2 * listen) * idle - 4 * wave + 2.8f * encouragement;
            twist = -5 + (13 * followScan - 4 * adjust) * idle - 2 * wave + encouragement - promptFocus;
            look = Mathf.Lerp(12, 1, wake) + (-4 * scan + 8 * checkDeck - 3 * straighten) * idle + 11 * nod -
                   4 * notice;
            headYaw = Mathf.Lerp(8, 19, wake) +
                      (28 * scan - 4 * followScan - 25 * listen - 13 * checkDeck) * idle + 5 * notice +
                      8 * wave;
            headRoll = (5 * scan - 8 * listen + 3 * checkDeck) * idle - 3.5f * wave + 2 * encouragement;
            headYaw = Mathf.Lerp(headYaw, -8, promptFocus);
            look = Mathf.Lerp(look, -4.5f, promptFocus);
            headRoll = Mathf.Lerp(headRoll, .5f, promptFocus);

            earTwitch = (HomeGesture(beat, 6.97f, .079f, .02f, .18f) + .43f * scan) * idle + .38f * attention;
            homeBlink =
                HomeGesture(beat, 1.42f, .069f, .016f, .116f) + HomeGesture(beat, 4.09f, .068f, .016f, .11f) +
                HomeGesture(beat, 9.11f, .058f, .031f, .115f) + HomeGesture(beat, 9.41f, .059f, .01f, .086f) +
                HomeGesture(beat, 14.8f, .09f, .03f, .136f) + HomeGesture(beat, 19.75f, .077f, .013f, .12f) +
                HomeGesture(beat, 22.17f, .074f, .02f, .12f);
            homeBlink *= 1 - attention;
            arms = 5 + 2.5f * breath;
            guard = -23 - 3 * breath;
            spread = 7 + 3 * wave;
            // 短い起動チェック。受信アンテナの跳ね返りの後、手首を掲げて確認する。
            float calibrate = HomeGesture(beat, 10.18f, .36f, .64f, .4f) * idle;
            float checkHand = HomeGesture(beat, 10.28f, .3f, .49f, .35f) * idle;
            antenna = (19 * HomeGesture(beat, .17f, .14f, .03f, .16f) -
                       8 * HomeGesture(beat, .36f, .09f, .01f, .13f) + 14 * scan - 12 * listen) *
                      idle;
            look += 21 * checkHand;
            headYaw -= 26 * checkHand;
            headRoll += 7 * checkHand;
            handLead += 39 * calibrate;
            handCurl += 42 * calibrate;
            handYaw -= 18 * calibrate;
            shoulder = 8 * adjust * idle;
            hip = (1 - calibrate) * wake * (1 - wave) * (1 - encouragement) * (1 - .72f * listen * idle);
            break;
        case "ready":
            float glance =
                HomeGesture(Mathf.Repeat(phase, 6.3f), sideSign > 0 ? 3.2f : 2.5f, .52f, .89f, .44f);
            float greet = HomeGesture(phase, sideSign > 0 ? .57f : .15f, .2f, .065f, .34f);
            headYaw = sideSign * Mathf.Lerp(-19, 29, glance);
            look = 1 + 12 * greet;
            tilt = 2 + 9 * greet;
            sink = .019f * greet;
            twist = -7 * sideSign;
            arms = -8 + 2 * breath;
            spread = 9;
            guard = -25 - 4 * breath;
            hip = sideSign > 0 ? 1 - greet : 0;
            break;
        case "dress":
            float inspect = HomeGesture(reactionAge, 0, .14f, .10f, .31f);
            look = 1;
            arms = 4 + 1.4f * breath;
            guard = -13 - 1.4f * breath;
            spread = 11;
            weightX = .014f * breath;
            switch (outfitSlot)
            {
            case 0:
            case 1:
                float sweep = Mathf.SmoothStep(-1, 1, (reactionAge - .12f) / .22f) * inspect;
                headYaw = 19 * sweep;
                headRoll = -12 * sweep;
                look -= 13 * inspect;
                break;
            case 2:
            case 5:
                tilt = -9 * inspect;
                look -= 3 * inspect;
                arms += 16 * inspect;
                spread += 7 * inspect;
                break;
            case 3:
            case 4:
                sink = .065f * inspect;
                tilt = 8 * inspect;
                look += 26 * inspect;
                weightZ = -.021f * inspect;
                spread += 2 * inspect;
                break;
            default:
                look += 10 * inspect;
                headYaw = -5 * inspect;
                weightX = -.021f * inspect;
                arms -= 6 * inspect;
                spread += 4 * inspect;
                break;
            }
            break;
        case "award":
            float gatherVictory =
                Mathf.SmoothStep(0, 1, phase / .19f) * (1 - Mathf.SmoothStep(0, 1, (phase - .19f) / .21f));
            victory = Mathf.SmoothStep(0, 1, (phase - .15f) / .32f) *
                      Mathf.SmoothStep(1, .79f, (phase - .53f) / .50f);
            float pump = HomeGesture(phase, .73f, .17f, .03f, .25f);
            float proud = Mathf.SmoothStep(0, 1, (phase - .62f) / .62f);
            victory += .16f * pump;
            twist = 13 * victory - 12 * gatherVictory;
            sink = .094f * gatherVictory + .019f * proud - .013f * pump;
            look = -4 + 13 * gatherVictory - 13 * victory + 17 * proud;
            lean = 7 * victory - 3 * gatherVictory;
            weightX = .067f * victory;
            headYaw = Mathf.Lerp(-18, 3, proud);
            headRoll = -7 * proud;
            wink = HomeGesture(phase, 1.25f, .056f, .079f, .13f);
            hip = .35f + .65f * proud;
            spread = 11 - 7 * proud;
            float saluteBeat = HomeGesture(phase, 1.55f, .22f, .32f, .31f);
            float acknowledge = HomeGesture(phase, 1.76f, .13f, .025f, .24f);
            victory -= .31f * saluteBeat;
            look += 10 * acknowledge;
            twist -= 8 * saluteBeat;
            antenna = 13 * pump - 10 * acknowledge;
            shoulder -= 9 * saluteBeat;
            break;
        case "tryAgain":
            float disappointment =
                Mathf.SmoothStep(0, 1, phase / .23f) * (1 - Mathf.SmoothStep(0, 1, (phase - .45f) / 1.4f));
            look = -5 + 25 * disappointment + breath * 2;
            headYaw = -12 * disappointment;
            sink = .058f * disappointment;
            tilt = 9 * disappointment;
            hip = .84f * Mathf.SmoothStep(0, 1, (phase - .73f) / .95f);
            float rally = HomeGesture(phase, 1.02f, .25f, .22f, .55f);
            encouragement = .56f * rally;
            headYaw += 11 * rally;
            look -= 6 * rally;
            twist += 12 * rally;
            antenna = -18 * disappointment + 13 * rally;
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
            float load = Mathf.Sin(Mathf.PI * launch);
            tilt = 5 + 9 * launch;
            sink = .048f * load;
            weightZ = .045f * launch - .026f * load;
            look = 3 * load;
            followThrough = -4 * stride;
            pace = FourLegged ? .16f : .19f;
            float plant = launch * Mathf.Cos(phase * speed * 2);
            weightX = (FourLegged ? .012f : .032f) * stride;
            sink += (heavy ? .040f : .022f) * launch * (.5f + .5f * plant);
            twist = (FourLegged ? -5 : -12) * stride;
            tilt += (FourLegged ? 4 : 2) * plant;
            shoulder = -5 * stride;
            guard -= 17 * launch;
            headYaw = 3 * stride;
            antenna = -14 * launch + 5 * plant;
            break;
        case "retreat":
            tilt = -3 - 8 * launch;
            sink = .035f * Mathf.Sin(Mathf.PI * launch);
            weightZ = -.045f * launch;
            look = 3 * launch;
            pace = -.13f;
            twist = 8 * stride;
            guard -= 24 * launch;
            arms -= 9 * launch;
            weightX = -.025f * stride;
            stride = -stride;
            break;
        case "dodge":
            float coil =
                Mathf.SmoothStep(0, 1, phase / .04f) * (1 - Mathf.SmoothStep(0, 1, (phase - .04f) / .085f));
            float lunge = Mathf.SmoothStep(0, 1, (phase - .025f) / .10f) *
                          (1 - Mathf.SmoothStep(0, 1, (phase - .14f) / .19f));
            twist = (23 * lunge - 7 * coil) * sideSign;
            tilt = 16 * lunge + 8 * coil;
            arms = 24 * lunge;
            guard = -15 - 37 * lunge;
            spread = 10 + 15 * lunge;
            lean = (-21 * lunge + 6 * coil) * sideSign;
            sink = .091f * lunge + .072f * coil;
            weightX = (.103f * lunge - .033f * coil) * sideSign;
            headRoll = 5 * lunge * sideSign;
            followThrough = 9 * lunge * sideSign;
            stride *= lunge;
            sidestep = .042f * lunge * sideSign;
            pace = -.035f * lunge;
            float catchStep = HomeGesture(phase, .126f, .07f, .015f, .125f);
            lean += 8 * catchStep * sideSign;
            headYaw = -8 * lunge * sideSign;
            antenna = 16 * catchStep * sideSign;
            sink += .027f * catchStep;
            break;
        case "charge":
            float gather = Mathf.SmoothStep(0, 1, phase / .23f);
            float close = Mathf.SmoothStep(0, 1, (phase - .07f) / .23f);
            sink = .095f * gather + .008f * close * breath;
            tilt = 12 * gather;
            arms = -13 - 14 * gather;
            guard = -16 - 53 * close;
            spread = 7 + 15 * gather - 6 * close;
            weightZ = -.038f * gather;
            look = 9 * gather - 5 * close;
            wingTuck = 22 * close;
            twist = (FourLegged ? 4 : 13) * gather;
            headYaw = -6 * close;
            handCurl = 11 * close;
            antenna = 13 * close;
            breathScale = .65f;
            break;
        case "attack":
        case "shoot":
        case "projectile":
            float release = 1 - Mathf.SmoothStep(0, 1, (phase - .035f) / .29f);
            arms = -26;
            spread = 10;
            handLead = 20;
            tilt = species == 0 ? 5 : 6;
            look = species == 0 ? 1 : 0;
            sink = species == 0 ? .045f : 0;
            ReachContact(false, release);
            float reboundTime = Mathf.Max(0, phase - .055f);
            followThrough =
                17 * Mathf.Sin(reboundTime * 26) * (1 - Mathf.SmoothStep(0, 1, reboundTime / .36f));
            // ロボットは反動を肩で受け、視線を相手に残す。
            tilt -= (species == 0 ? 8 : 13) * recoil;
            handCurl += (species == 0 ? 6 : 26) * recoil;
            sink += (species == 0 ? .024f : .026f) * recoil;
            weightZ -= .057f * recoil;
            look += species == 0 ? 2 * recoil : -4 * recoil + .22f * followThrough;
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
            if (FourLegged)
            {
                weightZ += .047f * burst;
                tilt = -14 * burst;
                headRoll = 5 * burst;
                followThrough = 12 * burst;
            }
            if (species == 1)
            {
                float slam = HomeGesture(phase, .013f, .09f, .05f, .29f);
                tilt += 12 * slam;
                sink += .073f * slam;
                handLead = -47 * slam;
                shoulder = -14 * slam;
            }
            if (Airborne)
            {
                floatLift = .057f * burst;
                finSweep = -12 * HomeGesture(phase, .14f, .16f, .02f, .21f);
                lean = (swimming ? 11 : 6) * burst;
            }
            break;
        case "melee":
            // 命中と同じフレームで拳を伸ばし、そこから構えに戻す。
            float punch = 1 - Mathf.SmoothStep(0, 1, (phase - .045f) / .30f);
            arms = -9;
            guard = -22;
            look = -5;
            ReachContact(true, punch);
            float carry =
                Mathf.SmoothStep(0, 1, phase / .10f) * (1 - Mathf.SmoothStep(0, 1, (phase - .10f) / .24f));
            followThrough = 10 * carry;
            float retract = HomeGesture(phase, .09f, .15f, .02f, .18f);
            twist += 9 * retract;
            handCurl += 26 * retract;
            guard -= 13 * retract;
            shoulder -= 9 * carry;
            weightX += .041f * retract;
            break;
        case "guard":
            float brace = .65f + .35f * Mathf.SmoothStep(0, 1, phase / .09f);
            float lockIn = Mathf.SmoothStep(0, 1, (phase - .045f) / .16f);
            sink = .12f * brace + .012f * Mathf.Sin(phase * 4) * lockIn;
            arms = -42 * brace + 5 * lockIn;
            guard = -86 * brace;
            tilt = 12 * brace;
            look = 5 * brace;
            spread = 3 * brace + 4 * (1 - lockIn);
            weightZ = -.04f * brace;
            breathScale = .42f;
            twist = -11 * lockIn;
            handLead = 9 * lockIn;
            shoulder = 7 * lockIn;
            break;
        case "heal":
        case "recover":
            float fold = Mathf.SmoothStep(0, 1, phase / .24f);
            float open = Mathf.SmoothStep(0, 1, (phase - .25f) / .39f);
            float inhale = open * Mathf.Sin((phase - .36f) * 4);
            sink = .13f * fold - .033f * open - .012f * inhale;
            tilt = 23 * fold - 6 * open;
            look = 13 * fold - 8 * open - 2 * inhale;
            twist = -7 * fold;
            arms = -7 - 19 * fold + 6 * open;
            guard = -12 - 53 * fold + 9 * open;
            handLead = 16 * fold;
            spread = 8 + 5 * fold + 3 * inhale;
            weightX = .059f * fold;
            weightZ = -.039f * fold;
            float reset = HomeGesture(phase, .32f, .21f, .07f, .42f);
            spread += 19 * reset;
            handCurl += 19 * (fold - open);
            look -= 13 * reset;
            headRoll = -7 * reset;
            antenna = 15 * reset;
            break;
        case "refill":
        case "recharge":
            float drawIn = Mathf.SmoothStep(0, 1, phase / .18f);
            float connect = Mathf.SmoothStep(0, 1, (phase - .13f) / .24f);
            sink = .049f * drawIn - .023f * connect;
            spread = 9 + 22 * drawIn - 5 * connect;
            look = -16 * connect - 4 * breath;
            arms = -9 - 17 * drawIn + 4 * connect;
            guard = -12 - 34 * connect;
            tilt = -7 * drawIn;
            followThrough = -5 * (drawIn - connect);
            break;
        case "win":
            float dip =
                Mathf.SmoothStep(0, 1, phase / .17f) * (1 - Mathf.SmoothStep(0, 1, (phase - .17f) / .18f));
            victory = .89f * Mathf.SmoothStep(0, 1, (phase - .16f) / .29f) *
                      Mathf.SmoothStep(1, .66f, (phase - .49f) / .54f);
            arms = -10 - 12 * victory;
            guard = -12 - 15 * dip;
            twist = 8 * victory;
            spread = 11 + 8 * victory;
            look = -3 + 5 * dip - 7 * victory;
            sink = .057f * dip;
            float triumph = HomeGesture(phase, .44f, .16f, .15f, .38f);
            if (FourLegged || Airborne)
            {
                tilt -= 10 * triumph;
                look -= 13 * triumph;
                finSweep = 18 * triumph;
                floatLift = .07f * triumph;
            }
            else
            {
                weightX = -.063f * victory;
                twist += 11 * triumph;
                lean = -6 * victory;
            }
            break;
        case "lose":
            float slump = Mathf.SmoothStep(0, 1, phase / .32f);
            float steady = Mathf.SmoothStep(0, 1, (phase - .38f) / .74f);
            sink = .20f * slump - .032f * steady;
            tilt = 19 * slump - 5 * steady;
            look = 24 * slump - 10 * steady;
            headYaw = -7 * steady;
            weightZ = -.038f * slump;
            spread = 8;
            shoulder = -8 * slump;
            lean = -6 * slump + 4 * steady;
            wingTuck = 17 * slump;
            break;
        }

        // 行動記録が切り替わる直前の1刻みで構え、命中フレームまでに腕を伸ばす。
        // ゲーム内の技の判定、飛び道具の発生時刻、再生速度は変えない。
        if (windup > 0)
        {
            float coil = Mathf.Sin(Mathf.PI * windup);
            float extend = Mathf.SmoothStep(0, 1, (windup - .23f) / .77f);
            ReachContact(closeStrike, extend);
            handLead -= 17 * coil;
            handCurl += 19 * coil;
            twist += 13 * coil;
            tilt -= 5 * coil;
            weightX += .028f * coil;
            weightZ -= .041f * coil;
            sink += .027f * coil;
            antenna *= 1 - extend;
            floatLift *= 1 - extend;
            finSweep *= 1 - extend;
            breath *= 1 - extend;
            stride *= 1 - extend;
            pace *= 1 - extend;
            sidestep *= 1 - extend;
            shoulder *= 1 - extend;
            lean *= 1 - extend;
            headYaw *= 1 - extend;
            headRoll *= 1 - extend;
            followThrough *= 1 - extend;
            wingTuck *= 1 - extend;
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
            // 手で衝撃を受けたあとに頭部とアンテナが追いつく。
            shoulder -= 9 * kick;
            guard -= 8 * kick;
            headRoll -= 6 * echo;
            antenna += 23 * echo;
            followThrough -= 10 * echo;
        }

        breath *= breathScale;
        var body = joints["Body"];
        if (FourLegged)
        {
            tilt *= .58f;
            twist *= .47f;
            lean *= .6f;
            sink *= .66f;
        }
        if (species == 29 && action != "inspect")
            twist -= phase * 145;
        Turn("Body", tilt, twist, lean + stride * 4);
        var weight = new Vector3(weightX, -.033f - sink + .008f * breath, weightZ);
        if (Airborne)
        {
            float lift = species is 16 or 24 or 25 or 28 ? .022f + .014f * breath
                                                         : .085f + .043f * breath - sink * .18f;
            body.localPosition = new Vector3(weightX, lift + floatLift, weightZ);
        }
        else
        {
            body.localPosition = weight + pelvis - body.localRotation * pelvis;
            float stagger = FourLegged          ? .015f
                            : home              ? -.182f
                            : action == "dress" ? 0
                            : action == "award" ? -.128f
                                                : .10f;
            GroundLegs(body, phase * speed / (2 * Mathf.PI), pace * launch, stagger, sidestep);
        }
        Turn("Head", look - tilt * .54f, headYaw - twist * .55f, headRoll - stride * 5 - lean * .45f);
        if (species == 0)
        {
            float blinkTime = Mathf.Repeat(phase, 7.3f);
            float distance = Mathf.Min(Mathf.Abs(blinkTime - 3.18f), Mathf.Abs(blinkTime - 6.58f));
            float blink = home ? homeBlink : Mathf.SmoothStep(1, 0, distance / .083f);
            float squint = Mathf.Max(jolt * .63f, .19f * encouragement);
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
            if (action == "idle" || action == "inspect")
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
        float wag = home ? -37 + 7 * Mathf.Sin(phase * 1.73f - .57f) + 4 * Mathf.Sin(phase * 2.37f) -
                               11 * wave + 12 * encouragement
                         : stride * 28 + breath * 8 - followThrough * .6f;
        // ドラゴンの尾が、のけぞった反動で床を突き抜けないようにする。
        float tailPitch = species == 3 && tilt < 0 ? -tilt * 1.22f : tilt / 3;
        if (swimming)
            wag += (running ? 21 : 11) * Mathf.Sin(phase * (running ? 9 : 4.5f) - .68f);
        else if (FourLegged)
            wag += 9 * Mathf.Sin(phase * (running ? speed : 3.3f) - .8f);
        if (species == 2 && idleCharacter)
            wag += 14 * Mathf.Sin(phase * 7.1f);
        Turn("Tail", -5 * breath + tailPitch + followThrough * .7f, wag);
        float gape = action == "ability"                       ? 36 * push
                     : action == "melee" || action == "attack" ? 22 * push
                                                               : 2;
        if (action == "win")
            gape += 27 * HomeGesture(phase, .44f, .14f, .17f, .32f);
        Turn("Jaw", gape + breath * 3);
        float mass = species == 1 || species == 9 ? .81f : species == 6 ? .37f : 1;
        for (int i = 0; i < 2; i++)
        {
            string side = sides[i];
            float mirror = i == 0 ? -1 : 1;
            float step = stride * mirror;
            float earRoll = home ? (i == 0 ? 12 : 5) * earTwitch : 4 * jolt + followThrough * .35f;
            if (species == 0)
                earRoll += antenna * (i == 1 ? 1 : .44f);
            if (species == 2 && idleCharacter)
                earRoll += earTwitch * (i == 1 ? 1 : .56f);
            Turn(side + "Ear", -4 * breath - tilt / 5 + followThrough * .5f, 0,
                 mirror * (3 * breath + earRoll));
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
            float encouragementFist = i == 0 ? encouragement : 0;
            float shoulderShift = i == 0 ? shoulder : -shoulder * .55f;
            float sway = i == 1 ? waveSway : 0;
            // 腰に手を置く間は、呼吸で手袋がベルトから離れないようにする。
            float armPitch = mass * (-step * 32 + arms - strike) - 82 * salute - fist * 111 -
                             28 * encouragementFist + shoulderShift;
            float armRoll = mirror * (spread + 23 * salute + fist * 9 + shoulderShift * .4f) + sway * .35f;
            Turn(side + "Arm", Mathf.Lerp(armPitch, 14, handOnHip), i == 1 ? handYaw : 27 * encouragementFist,
                 Mathf.Lerp(armRoll, 12, handOnHip));
            float elbow = mass * (-Mathf.Abs(step) * 28 + guard - (i == 1 ? handCurl : 0)) - 58 * salute -
                          fist * 36 - 75 * encouragementFist;
            Turn(side + "Forearm", Mathf.Lerp(elbow, -42, handOnHip),
                 Mathf.Lerp(mirror * guard * .34f + 10 * encouragementFist, -4, handOnHip),
                 -handOnHip * 59 + sway);
            if (species == 0 && i == 1)
            {
                // 前腕は固定して、手のひらだけをこちらへ向ける。
                joints["RightWrist"].localRotation =
                    Quaternion.AngleAxis(145 * salute, new Vector3(.043f, -.160f, .039f).normalized);
                Turn("RightFingers", 29 * salute);
                Turn("RightFingerTips", 50 * salute);
            }
            float wing = species == 18 ? Mathf.Sin(phase * 13) * 32
                         : running     ? stride * 28
                                       : breath * (species == 6 ? 19 : 12);
            if (action == "ability")
                wing += species == 7 ? -35 * push : 48 * push;
            wing += finSweep - wingTuck;
            if (species is 8 or 18 or 30)
                wing += 7 * Mathf.Sin(phase * (species == 18 ? 26 : 8) - .63f);
            else if (swimming)
                wing += 6 * Mathf.Sin(phase * 4.5f - .31f);
            if (action == "attack" || action == "shoot" || action == "projectile")
                wing += -22 * recoil + .50f * followThrough;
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
