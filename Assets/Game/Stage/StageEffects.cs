using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;
using UnityEngine.Rendering;

namespace Paramon
{
public sealed partial class Stage
{
    const float ImpactDuration = .31f;
    const float ImpactLightDuration = .19f;
    const float ProjectileLightStrength = .8f;
    const float ProjectileHeight = 1.06f;
    const int ShellSides = 16;
    const float MuzzleOffset = .48f;
    static readonly Color Fire = new Color(1f, .29f, .07f);
    static readonly Color Ice = new Color(.16f, .72f, 1f);
    static readonly Color Lightning = new Color(.58f, .29f, 1f);
    static readonly Color GuardLight = new Color(.32f, .91f, 1f);
    static readonly Color Amber = new Color(1f, .75f, .28f);
    static readonly Color HealLight = new Color(.38f, 1f, .55f);
    static readonly Color Ivory = new Color(1f, .96f, .81f);
    static readonly Color[] ElementColors = { Fire, Ice, Lightning };
    static readonly Vector3[] ShellRing = MakeRing();
    static readonly int PulseA = Shader.PropertyToID("_ParamonPulseA");
    static readonly int PulseB = Shader.PropertyToID("_ParamonPulseB");
    static readonly int LightA = Shader.PropertyToID("_ParamonLightA");
    static readonly int LightB = Shader.PropertyToID("_ParamonLightB");

    readonly List<Vector3> effectVertices = new List<Vector3>(2048);
    readonly List<Color> effectColors = new List<Color>(2048);
    readonly List<Vector2> effectProfiles = new List<Vector2>(2048);
    readonly List<int> effectTriangles = new List<int>(4096);
    readonly Vector3[] dodgeMotion = new Vector3[2];
    readonly Vector3[] impactPoints = new Vector3[2];
    readonly Vector3[] impactDirections = new Vector3[2];
    readonly Color[] impactColors = new Color[2];
    readonly bool[] guardedImpacts = new bool[2];
    Mesh effectMesh;
    Material effectMaterial;
    MeshRenderer effectRenderer;
    Vector4 pulseA, pulseB;
    Vector4 lightA, lightB;

    void AddPulseLight(Vector3 point, Color tint, float strength)
    {
        if (strength <= pulseB.w)
            return;

        var pulse = new Vector4(point.x, point.y, point.z, strength);
        var light = new Vector4(tint.r, tint.g, tint.b, 0);
        if (strength > pulseA.w)
        {
            pulseB = pulseA;
            lightB = lightA;
            pulseA = pulse;
            lightA = light;
        }
        else
        {
            pulseB = pulse;
            lightB = light;
        }
    }

    static Vector3[] MakeRing()
    {
        var ring = new Vector3[ShellSides];
        for (int i = 0; i < ring.Length; i++)
        {
            float angle = i * (2 * Mathf.PI / ring.Length);
            ring[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
        }
        return ring;
    }

    void PresentEffects()
    {
        Shader.SetGlobalVector(PulseA, pulseA);
        Shader.SetGlobalVector(PulseB, pulseB);
        Shader.SetGlobalVector(LightA, lightA);
        Shader.SetGlobalVector(LightB, lightB);

        if (effectVertices.Count == 0)
        {
            if (effectRenderer)
                effectRenderer.enabled = false;
            return;
        }

        if (!effectMesh)
        {
            var effects = new GameObject("Battle effects");
            effects.transform.SetParent(transform, false);
            effectMesh = new Mesh { name = "Battle effects" };
            effectMesh.MarkDynamic();
            effects.AddComponent<MeshFilter>().sharedMesh = effectMesh;
            effectMaterial = new Material(Resources.Load<Shader>("Pulse"));
            effectRenderer = effects.AddComponent<MeshRenderer>();
            effectRenderer.sharedMaterial = effectMaterial;
            effectRenderer.shadowCastingMode = ShadowCastingMode.Off;
            effectRenderer.receiveShadows = false;
        }
        // 弾の数で頂点数が変わるので、前のフレームの三角形を先に消す。
        effectMesh.Clear();
        effectMesh.SetVertices(effectVertices);
        effectMesh.SetColors(effectColors);
        effectMesh.SetUVs(0, effectProfiles);
        effectMesh.SetTriangles(effectTriangles, 0);
        effectRenderer.enabled = true;
    }

    void OnDisable()
    {
        Shader.SetGlobalVector(PulseA, Vector4.zero);
        Shader.SetGlobalVector(PulseB, Vector4.zero);
        Shader.SetGlobalVector(LightA, Vector4.zero);
        Shader.SetGlobalVector(LightB, Vector4.zero);
    }

    void OnDestroy()
    {
        landscape?.Release();
        if (effectMesh)
            Destroy(effectMesh);
        if (effectMaterial)
            Destroy(effectMaterial);
    }

    static Color Opacity(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    void EffectVertex(Vector3 point, Color tint, Vector2 profile = default)
    {
        effectVertices.Add(point);
        effectColors.Add(tint);
        effectProfiles.Add(profile);
    }

    void EffectTriangle(int a, int b, int c)
    {
        effectTriangles.Add(a);
        effectTriangles.Add(b);
        effectTriangles.Add(c);
    }

    void EffectQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color head, Color tail, bool soft = false)
    {
        int start = effectVertices.Count;
        EffectVertex(a, head, soft ? Vector2.left : Vector2.zero);
        EffectVertex(b, head, soft ? Vector2.right : Vector2.zero);
        EffectVertex(c, tail, soft ? Vector2.right : Vector2.zero);
        EffectVertex(d, tail, soft ? Vector2.left : Vector2.zero);
        EffectTriangle(start, start + 1, start + 2);
        EffectTriangle(start, start + 2, start + 3);
    }

    void GlowDisc(Vector3 center, Vector3 horizontal, Vector3 vertical, Color tint)
    {
        int start = effectVertices.Count;
        EffectVertex(center - horizontal - vertical, tint, new Vector2(-1, -1));
        EffectVertex(center + horizontal - vertical, tint, new Vector2(1, -1));
        EffectVertex(center + horizontal + vertical, tint, new Vector2(1, 1));
        EffectVertex(center - horizontal + vertical, tint, new Vector2(-1, 1));
        EffectTriangle(start, start + 1, start + 2);
        EffectTriangle(start, start + 2, start + 3);
    }

    void EffectTip(Vector3 tip, Vector3 left, Vector3 right, Color head, Color tail)
    {
        int start = effectVertices.Count;
        EffectVertex(tip, head);
        EffectVertex(left, tail);
        EffectVertex(right, tail);
        EffectTriangle(start, start + 1, start + 2);
    }

    void FieldRing(Vector3 center, Vector3 horizontal, Vector3 vertical, float radius, float width,
                   float turn, int arcs, Color tint)
    {
        const int segments = 5;
        float step = 2 * Mathf.PI / (arcs * (segments + 1));
        var transparent = Opacity(tint, 0);
        for (int arc = 0; arc < arcs; arc++)
        {
            float angle = turn + arc * (2 * Mathf.PI / arcs);
            for (int i = 0; i < segments; i++)
            {
                float a = angle + i * step;
                var from = horizontal * Mathf.Cos(a) + vertical * Mathf.Sin(a);
                var to = horizontal * Mathf.Cos(a + step) + vertical * Mathf.Sin(a + step);
                float fromWidth = i == 0 ? 0 : width;
                float toWidth = i == segments - 1 ? 0 : width;
                EffectQuad(center + from * radius, center + to * radius, center + to * (radius - toWidth),
                           center + from * (radius - fromWidth), tint, transparent);
            }
        }
    }

    void Streak(Vector3 from, Vector3 to, float startWidth, float endWidth, Color start, Color end,
                bool soft = false)
    {
        var across = Vector3.Cross(to - from, lens.transform.forward).normalized;
        EffectQuad(from - across * startWidth, from + across * startWidth, to + across * endWidth,
                   to - across * endWidth, start, end, soft);
    }

    void DrawCrystal(Vector3 point, Vector3 forward, float radius, float opacity)
    {
        const int sides = 6;
        Vector3 vertical = Vector3.ProjectOnPlane(Vector3.up, forward).normalized;
        Vector3 side = Vector3.Cross(forward, vertical);
        var towardCamera = (lens.transform.position - point).normalized;
        Vector3 front = point + forward * (radius * 1.44f) + vertical * (radius * .12f);
        Vector3 back = point - forward * (radius * 1.85f) - vertical * (radius * .18f);
        Vector3 near = point + forward * (radius * .48f);
        Vector3 far = point - forward * (radius * .66f);
        var frost = new Color(.78f, .95f, 1);
        var blue = new Color(.055f, .22f, .40f);
        float viewAlong = Vector3.Dot(forward, towardCamera);
        for (int i = 0; i < sides; i++)
        {
            float a = (i + .22f) * (2 * Mathf.PI / sides);
            float b = a + 2 * Mathf.PI / sides;
            Vector3 normalA = vertical * Mathf.Cos(a) + side * Mathf.Sin(a);
            Vector3 normalB = vertical * Mathf.Cos(b) + side * Mathf.Sin(b);
            Vector3 normal = (normalA + normalB).normalized;
            float facing = Vector3.Dot(normal, towardCamera);
            Vector3 from = normalA * (radius * (i == 1 ? .69f : .85f));
            Vector3 to = normalB * (radius * (i == 0 ? .69f : .85f));
            float light = Mathf.Clamp01(.42f + normal.y * .60f - normal.x * .33f);
            Color facet = Opacity(Color.Lerp(blue, Ice, light), opacity * .83f);
            Color edge = Opacity(Color.Lerp(Ice, frost, light), opacity * (.29f + light * .49f));
            Vector3 nearA = near + from;
            Vector3 nearB = near + to;
            Vector3 farA = far + from * .67f;
            Vector3 farB = far + to * .67f;
            if (facing > 0)
            {
                EffectQuad(nearA, nearB, farB, farA, facet, Opacity(facet, facet.a * .62f));
                Streak(farA, nearA, radius * .018f, radius * .028f, Opacity(edge, 0), edge);
                if (light > .58f)
                {
                    Vector3 glint = Vector3.Lerp(nearA, nearB, .28f);
                    EffectTip(glint, Vector3.Lerp(farA, farB, .48f), Vector3.Lerp(nearA, nearB, .67f),
                              Opacity(frost, opacity * .66f), Opacity(frost, 0));
                }
            }
            if (facing + viewAlong * 1.05f > 0)
            {
                EffectTip(front, nearA, nearB, edge, facet);
                Streak(nearA, front, radius * .024f, radius * .01f, edge, Opacity(edge, edge.a * .65f));
            }
            if (facing - viewAlong * .44f > 0)
                EffectTip(back, farB, farA, Opacity(Ice, opacity * .34f), facet);
        }
    }

    void DrawLightningCore(Vector3 point, Vector3 across, Vector3 up, float radius, float opacity)
    {
        float bend = .18f * Mathf.Sin(ActionTime * 35);
        var root = point + across * (radius * 1.39f) + up * (radius * bend);
        var knee = point + across * (radius * .44f) + up * (radius * (.53f + bend));
        var split = point + across * (radius * .06f) - up * (radius * .29f);
        var hot = Opacity(Color.Lerp(Lightning, Ivory, .88f), opacity);
        var cold = Opacity(Color.Lerp(Lightning, Ivory, .46f), opacity * .78f);
        Streak(root, knee, radius * .022f, radius * .096f, cold, hot);
        Streak(knee, split, radius * .092f, radius * .084f, hot, hot);
        for (int branch = 0; branch < 2; branch++)
        {
            float sign = branch == 0 ? 1 : -1;
            var branchRoot = branch == 0 ? split : knee;
            var elbow =
                point - across * (radius * (.70f - sign * .10f)) + up * (radius * (.58f * sign - bend));
            var tip = elbow - across * (radius * 1.04f) + up * (radius * .42f * sign);
            float width = radius * (branch == 0 ? .073f : .046f);
            Streak(branchRoot, elbow, width, width * .73f, branch == 0 ? hot : cold, cold);
            Streak(elbow, tip, width * .73f, radius * .008f, cold, Opacity(cold, 0));
        }
    }

    // 勝者にカメラを寄せる前に、もう一方は光の中から格納庫へ戻す。
    bool Recall(Transform body, float age)
    {
        if (age < .23f)
            return false;
        if (age >= .97f)
            return true;
        float gather = Mathf.SmoothStep(0, 1, (age - .33f) / .34f);
        float launch = Mathf.Clamp01((age - .62f) / .35f);
        var floor = body.position;
        var up = Vector3.up;
        var tint = winner == 0 ? GuardLight : Amber;
        var center = floor + up * (.93f + launch * launch * 4.1f);
        float light = Mathf.SmoothStep(0, 1, (age - .23f) / .25f) * (1 - launch);
        if (gather < 1)
        {
            body.localScale = Vector3.one * (1 - gather);
            body.position = Vector3.Lerp(floor, center, gather);
        }
        for (int i = 0; i < 3; i++)
        {
            float sweep = Mathf.Clamp01((age - .23f - .054f * i) / .44f);
            float radius = Mathf.Lerp(.97f - .09f * i, .06f, sweep * sweep);
            var ring = Vector3.Lerp(floor + up * (.05f + i * .88f), center, sweep);
            FieldRing(ring, Vector3.right, Vector3.forward, radius, .087f, age * 8 + i, 4,
                      Opacity(tint, light * (1 - sweep)));
        }
        float halo = (.38f + .53f * Mathf.Sin(Mathf.PI * gather)) * light;
        GlowDisc(center, lens.transform.right * halo, lens.transform.up * halo, Opacity(tint, .89f * light));
        AddPulseLight(center, tint, light * 1.4f);
        if (launch > 0)
        {
            var tail = floor + up * (.93f + launch * launch);
            Streak(center, tail, .12f, .015f, Opacity(Ivory, light), Opacity(tint, 0), true);
            DrawOrb(center, up, .12f, tint, null, light);
        }
        return gather >= 1;
    }

    void DrawOrb(Vector3 point, Vector3 forward, float radius, Color tint, BattleElement? element,
                 float opacity = 1)
    {
        var view = lens.transform;
        var cameraRight = view.right;
        var cameraUp = view.up;
        Vector3 across = Vector3.ProjectOnPlane(forward, view.forward);
        across = across.sqrMagnitude > .01f ? across.normalized : cameraRight;
        Vector3 perpendicular = Vector3.Cross(view.forward, across);
        GlowDisc(point, cameraRight * (radius * 1.72f), cameraUp * (radius * 1.72f),
                 Opacity(tint, opacity * (element == BattleElement.Ice ? .20f : .43f)));

        switch (element)
        {
        case BattleElement.Fire:
            GlowDisc(point - across * (radius * .47f), across * (radius * 1.74f),
                     perpendicular * (radius * 1.16f), Opacity(Fire, opacity * .87f));
            GlowDisc(point + across * (radius * .14f), across * (radius * 1.10f),
                     perpendicular * (radius * .80f), Opacity(Amber, opacity * .86f));
            GlowDisc(point + across * (radius * .38f) + perpendicular * (radius * .10f),
                     across * (radius * .65f), perpendicular * (radius * .53f),
                     Opacity(Ivory, opacity * .84f));
            break;
        case BattleElement.Ice:
            DrawCrystal(point, forward.sqrMagnitude > .001f ? forward : across, radius, opacity);
            break;
        case BattleElement.Lightning:
            DrawLightningCore(point, across, perpendicular, radius, opacity);
            break;
        default:
            GlowDisc(point, across * (radius * 1.16f), perpendicular * (radius * .84f),
                     Opacity(Color.Lerp(tint, Ivory, .8f), opacity * .94f));
            break;
        }
    }

    void DrawTrail(Vector3 point, Vector3 forward, float length, BattleElement element)
    {
        int segments = element == BattleElement.Fire ? 8 : 5;
        Color tint = ElementColors[(int)element];
        var up = Vector3.up;
        var side = Vector3.Cross(up, forward).normalized;
        Vector3 viewForward = lens.transform.forward;
        float time = ActionTime * 8;
        float visibility = Mathf.Clamp01(length * 3);
        for (int strip = 0; strip < 2; strip++)
        {
            Vector3 previous = point;
            Vector3 previousWidth = Vector3.Cross(forward, viewForward).normalized * .06f;
            Color previousColor = Opacity(Color.Lerp(tint, Ivory, .39f), .73f * visibility);
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float offset = strip == 0 ? 1 : -1;
                Vector3 axis = up;
                float width;
                float sway;
                switch (element)
                {
                case BattleElement.Fire:
                    float angle = t * 4.6f - time + strip * Mathf.PI;
                    axis = up * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                    sway = Mathf.Sin(t * Mathf.PI) * (.12f + .11f * t);
                    width = (.105f + .075f * t) * (1 - t);
                    break;
                case BattleElement.Ice:
                    axis = (up + side * (offset * .52f)).normalized;
                    sway = offset * t * (.12f - .05f * t);
                    width = .058f * (1 - t * .8f);
                    break;
                default:
                    axis = (up + side * (offset * .65f)).normalized;
                    sway = (i % 2 == 0 ? -.48f : 1) * offset * t * .22f;
                    width = .039f * (1 - t * .73f);
                    break;
                }
                Vector3 next = point - forward * (length * t) + axis * (sway * visibility);
                Vector3 across = Vector3.Cross(next - previous, viewForward).normalized * width;
                var color = Opacity(Color.Lerp(tint, Ivory, (1 - t) * .43f), (1 - t) * .72f * visibility);
                EffectQuad(previous - previousWidth, previous + previousWidth, next + across, next - across,
                           previousColor, color, soft: true);
                previous = next;
                previousWidth = across;
                previousColor = color;
            }
        }

        int particles = element == BattleElement.Fire ? 7 : 4;
        var view = lens.transform;
        for (int i = 0; i < particles; i++)
        {
            float cycle = Mathf.Repeat(ActionTime * (2.7f + i * .11f) + i * .381966f, 1);
            float t = .15f + cycle * .85f;
            float angle = i * 2.39996f + cycle * 1.28f;
            Vector3 radial = up * Mathf.Cos(angle) + side * Mathf.Sin(angle);
            float reach = (.06f + cycle * cycle * .31f) * visibility;
            Vector3 head = point - forward * (length * t) + radial * reach;
            Vector3 tail = point - forward * (length * Mathf.Min(1, t + .13f)) + radial * (reach * .82f);
            float fade = Mathf.Sin(cycle * Mathf.PI) * visibility;
            Color hot = Opacity(Color.Lerp(tint, Ivory, .57f), fade * .71f);
            if (element == BattleElement.Ice)
            {
                float size = (.022f + (i % 3) * .009f) * fade;
                EffectTip(head + radial * size, head - forward * (size * 1.9f), head + view.up * size, hot,
                          Opacity(Ice, fade * .27f));
            }
            else
            {
                Streak(head, tail, .021f * fade, .003f, hot, Opacity(tint, 0), soft: true);
            }
        }
    }

    void DrawProjectiles()
    {
        float travel = Mathf.Clamp01((ActionTime - frameStarted) / frameDuration);
        for (int i = 0; i < frame.Projectiles.Count; i++)
        {
            var shot = frame.Projectiles[i];
            var end = new Vector3(shot.X, ProjectileHeight, shot.Z);
            var origin = new Vector3(shot.FromX, ProjectileHeight, shot.FromZ);
            Vector3 point = Vector3.Lerp(origin, end, travel);
            Vector3 velocity = end - origin;
            float speed = velocity.magnitude;
            Vector3 owner = shot.PlayerOwned ? new Vector3(frame.PlayerX, ProjectileHeight, frame.PlayerZ)
                                             : new Vector3(frame.EnemyX, ProjectileHeight, frame.EnemyZ);
            Vector3 forward = speed > .001f ? velocity / speed : (point - owner).normalized;

            // 補間の境目で突然短くせず、発射した側の体まで尾を引かない。
            float room = Mathf.Max(0, Vector3.Dot(point - owner, forward) - MuzzleOffset);
            float range = shot.Element == BattleElement.Ice ? .80f : 1.07f;
            float length = Mathf.Min(room, Mathf.Min(speed * .94f, range));
            if (length > .045f)
                DrawTrail(point, forward, length, shot.Element);

            Color tint = ElementColors[(int)shot.Element];
            DrawOrb(point, forward, .22f, tint, shot.Element);
            AddPulseLight(point, tint, ProjectileLightStrength);
        }
    }

    // 実演は弾の移動量を渡さないので、同じ光の芯だけを描く。
    void Glow(Vector3 point, Vector3 scale, int tint, Quaternion rotation)
    {
        Color color = ElementColors[tint];
        DrawOrb(point, rotation * Vector3.right, scale.x * .59f, color, (BattleElement)tint);
        AddPulseLight(point, color, ProjectileLightStrength);
    }

    readonly int[] impactModels = new int[2];

    void RecordImpact(BattleFrame current, int side, bool guarded, bool playerOwned)
    {
        Vector3 center = targets[side] + Vector3.up * ProjectileHeight;
        var direction = directions[side] * Vector3.forward;
        Color tint = Amber;
        float nearest = Mathf.Pow(19 * frameDuration + .45f, 2);
        // 前のスナップショットから消えた弾があれば、そちら側に接触点を寄せる。
        if (frame != null)
            for (int i = 0; i < frame.Projectiles.Count; i++)
            {
                var projectile = frame.Projectiles[i];
                if (matchedProjectiles.Contains(i) || projectile.PlayerOwned == playerOwned)
                    continue;
                var offset = new Vector3(projectile.X, ProjectileHeight, projectile.Z) - center;
                if (offset.sqrMagnitude < nearest && offset.sqrMagnitude > .001f)
                {
                    nearest = offset.sqrMagnitude;
                    direction = offset.normalized;
                    tint = ElementColors[(int)projectile.Element];
                }
            }

        impactModels[side] = playerOwned ? EnemyImpact(current, center, ref direction, ref tint) : 0;
        lastImpact[side] = ActionTime;
        guardedImpacts[side] = guarded;
        impactDirections[side] = direction;
        impactColors[side] = tint;
        Vector3 forward = directions[side] * Vector3.forward;
        // 正面の弾はガードの湾曲した面に合わせ、範囲外なら本来の着弾方向を使う。
        float facing = Vector3.Dot(forward, direction);
        // 胴の長い相手に正面から当たると、中心から一定距離では火花が胸の中に隠れる。
        float contact = guarded && facing > .55f ? Mathf.Lerp(.53f, .89f, facing * facing)
                                                 : Mathf.Lerp(.37f, actors[side].ChestDepth, facing);
        impactPoints[side] = center + direction * contact;
    }

    Vector3 ImpactSurface(int side, out Vector3 direction)
    {
        Vector3 point = impactPoints[side] + bodyOffset[side];
        direction = impactDirections[side];
        if (bodyOffset[side].sqrMagnitude > 0)
        {
            float close = Mathf.SmoothStep(0, 1, bodyOffset[side].magnitude / .31f);
            Transform body = actors[side].transform;
            direction = Vector3.Slerp(direction, body.forward, close);
            Vector3 center = body.position + Vector3.up * ProjectileHeight;
            float reach = guardedImpacts[side] ? .89f : actors[side].ChestDepth;
            point = Vector3.Lerp(point, center + body.forward * reach, close);
        }
        return point;
    }

    void DrawImpact(int side, float age)
    {
        if (age < 0 || age >= ImpactDuration)
            return;
        Vector3 point = ImpactSurface(side, out var direction);
        bool guarded = guardedImpacts[side];
        Color tint = guarded ? GuardLight : impactColors[side];
        if (impactModels[side] != 0)
            DrawEnemyImpact(impactModels[side], point, direction, tint, age, guarded);
        if (age < ImpactLightDuration)
            AddPulseLight(point, tint, 1.1f * (1 - age / ImpactLightDuration));
        float fade = 1 - age / ImpactDuration;
        float distance = 1 - fade * fade;
        if (age < .16f)
        {
            float flash = 1 - age / .16f;
            DrawOrb(point, direction, .11f + .13f * (1 - flash), tint, null, flash * .83f);
        }

        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        var view = lens.transform;
        if (side == 1 && preview >= 0)
        {
            // 白い的の上では火花が見えにくい。ふちまで伝わった衝撃を弾と同じ色で見せる。
            float wave = Mathf.InverseLerp(.03f, .30f, age);
            float intensity = Mathf.Sin(Mathf.PI * wave);
            float radius = Mathf.Lerp(.59f, .94f, 1 - (1 - wave) * (1 - wave));
            var center = point - direction * .09f;
            FieldRing(center, right, Vector3.up, radius, .14f, -.31f + wave * .22f, 6,
                      Opacity(tint, intensity));
            FieldRing(center, right, Vector3.up, radius + .012f, .036f, -.31f + wave * .22f, 6,
                      Opacity(Ivory, .9f * intensity));
        }
        if (!guarded)
            FieldRing(point + direction * .025f, right, Vector3.up, .07f + distance * .44f, .056f * fade,
                      .42f, 2, Opacity(Color.Lerp(tint, Ivory, .40f), fade * .69f));
        int sparks = guarded ? 7 : 13;
        for (int i = 0; i < sparks; i++)
        {
            float angle = i * 2.39996f + side * .6f;
            Vector3 spread = right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
            float speed = 1.49f + (i % 7) * .44f;
            Vector3 velocity = spread * speed + direction * (guarded ? 1.79f : .44f + (i % 3) * .31f);
            float gravity = guarded ? 2.9f : 7.4f;
            float ageTail = Mathf.Max(0, age - (.028f + (i % 4) * .014f));
            Vector3 tip = point + velocity * age + Vector3.down * (.5f * gravity * age * age);
            Vector3 tail = point + velocity * ageTail + Vector3.down * (.5f * gravity * ageTail * ageTail);
            float intensity = Mathf.Pow(fade, 1.05f + (i % 5) * .22f);
            float width = (.012f + (i % 3) * .008f) * fade;
            Color hot = Opacity(Color.Lerp(tint, Ivory, .72f), intensity * .94f);
            Streak(tip, tail, width, .003f, hot, Opacity(tint, 0), soft: true);
            if (i % 4 == 0)
                GlowDisc(tip, view.right * (.04f + width), view.up * (.04f + width),
                         Opacity(tint, intensity * .67f));
        }

        if (!guarded)
        {
            var ground = new Vector3(point.x, .045f, point.z);
            FieldRing(ground, Vector3.right, Vector3.forward, .18f + distance * .68f, .11f * fade, .4f, 3,
                      Opacity(tint, .61f * fade));
        }
    }

    void DrawGuard(int side, Vector3 center, Vector3 forward, float phase, float impact)
    {
        const int bands = 7;
        float arrive = Mathf.SmoothStep(.53f, 1, phase / .11f);
        bool guarded = guardedImpacts[side];
        float flare = guarded && impact >= 0 ? Mathf.Clamp01(1 - impact / ImpactDuration) : 0;
        float reflectionRadius = .035f + 1.43f * (1 - flare);
        Vector3 contact = flare > 0 ? ImpactSurface(side, out _) : Vector3.zero;
        // 着弾の反射が消えてから球面の反射を戻す。
        float light = guarded && impact >= 0 ? Mathf.Clamp01((impact - ImpactLightDuration) / .06f) : 1;
        AddPulseLight(center + forward * .65f, GuardLight, .23f * arrive * light);
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 view = (lens.transform.position - center).normalized;
        int start = effectVertices.Count;
        for (int row = 0; row <= bands; row++)
        {
            float latitude = Mathf.Lerp(.02f, 1.82f, row / (float)bands);
            float sinLatitude = Mathf.Sin(latitude);
            float cosLatitude = Mathf.Cos(latitude);
            float spread = sinLatitude * (.82f + arrive * .18f);
            float depth = .43f + cosLatitude * .46f;
            float rim = row == bands - 1 ? .61f : row == bands ? .29f : .03f;
            for (int i = 0; i < ShellSides; i++)
            {
                Vector3 radial = ShellRing[i];
                Vector3 tangent = right * radial.x + Vector3.up * radial.y;
                Vector3 offset = right * (radial.x * .70f) + Vector3.up * (radial.y * .81f);
                Vector3 normal = tangent * sinLatitude + forward * cosLatitude;
                float grazing = 1 - Mathf.Abs(Vector3.Dot(normal, view));
                float highlight = Mathf.Clamp01(radial.y * .61f - radial.x * .42f);
                Vector3 surface = center + offset * spread + forward * depth;
                float reflection = 0;
                if (flare > 0)
                {
                    float distance = Vector3.Distance(surface, contact);
                    float crest = Mathf.Clamp01(1 - Mathf.Abs(distance - reflectionRadius) / .26f);
                    reflection = flare * crest * crest;
                }
                Color tint = Color.Lerp(new Color(.15f, .58f, .80f), GuardLight, .32f + .52f * grazing);
                tint = Color.Lerp(tint, Ivory, .23f * highlight + .46f * reflection);
                float coating = grazing * grazing * grazing * (.13f + highlight * .14f);
                EffectVertex(surface,
                             Opacity(tint, Mathf.Min(.87f, rim + coating + reflection * .59f) * arrive));
                if (row == bands)
                    continue;
                int a = start + row * ShellSides + i;
                int b = start + row * ShellSides + (i + 1) % ShellSides;
                EffectTriangle(a, b, b + ShellSides);
                EffectTriangle(a, b + ShellSides, a + ShellSides);
            }
        }
    }

    void DrawRestore(Vector3 ground, float phase, bool heal)
    {
        Color tint = heal ? HealLight : Amber;
        float appear = Mathf.Clamp01(phase * 8);
        float circle = phase * (heal ? .92f : -1.22f);
        var floor = ground + Vector3.up * .07f;
        FieldRing(floor, Vector3.right, Vector3.forward, heal ? .84f : .77f, .073f, circle, 3,
                  Opacity(tint, appear * .81f));
        float pulse = Mathf.Repeat(phase * .82f, 1);
        float floorRadius = heal ? .62f + pulse * .40f : 1.05f - pulse * .43f;
        FieldRing(floor, Vector3.right, Vector3.forward, floorRadius, .055f, -circle, 2,
                  Opacity(tint, appear * Mathf.Sin(pulse * Mathf.PI) * .42f));
        var view = lens.transform;
        int count = heal ? 5 : 6;
        for (int i = 0; i < count; i++)
        {
            float progress = Mathf.Repeat(phase * (heal ? .73f : .92f) + i / (float)count, 1);
            float fade = Mathf.Sin(progress * Mathf.PI) * appear;
            float angle = i * 2.39996f + circle;
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            float height = heal ? .22f + progress * 1.62f : .33f + (1 - progress) * 1.43f;
            float reach = heal ? .83f - progress * .09f : .88f - progress * .42f;
            var point = ground + radial * reach + Vector3.up * height;
            float size = heal ? .085f + .035f * progress : .098f;
            var across = view.right * size;
            var up = view.up * size;
            var trail = point;
            float angularSpeed = heal ? 1.65f : -2.25f;
            for (int segment = 1; segment <= 3; segment++)
            {
                float behind = Mathf.Min(progress, segment * .086f);
                float previousAngle = angle - behind * angularSpeed;
                var previousRadial = new Vector3(Mathf.Cos(previousAngle), 0, Mathf.Sin(previousAngle));
                float previousHeight = height + behind * (heal ? -1.62f : 1.43f);
                float previousReach = reach + behind * (heal ? .09f : .42f);
                var next = ground + previousRadial * previousReach + Vector3.up * previousHeight;
                Color start = Opacity(tint, fade * .63f * (1 - (segment - 1) / 3f));
                Color end = Opacity(tint, fade * .63f * (1 - segment / 3f));
                Streak(trail, next, .047f - (segment - 1) * .013f, .047f - segment * .013f, start, end,
                       soft: true);
                trail = next;
            }
            GlowDisc(point, across * 1.88f, up * 1.88f, Opacity(tint, fade * .48f));
            Color solid = Opacity(Color.Lerp(tint, Ivory, .68f), fade * .91f);
            if (heal)
            {
                var stem = across * .29f;
                var bar = up * .29f;
                EffectQuad(point - stem - up, point + stem - up, point + stem + up, point - stem + up, solid,
                           solid);
                EffectQuad(point - across - bar, point - stem - bar, point - stem + bar, point - across + bar,
                           solid, solid);
                EffectQuad(point + stem - bar, point + across - bar, point + across + bar, point + stem + bar,
                           solid, solid);
            }
            else
            {
                // 下向きの矢じりが、体の外から中心へ巻き込まれる。
                var tip = point - up * .63f;
                var bend = point - up * .05f;
                var shoulder = point + up * .46f;
                EffectQuad(tip, bend, shoulder - across, shoulder - across - up * .58f, solid, solid);
                EffectQuad(bend, tip, shoulder + across - up * .58f, shoulder + across, solid, solid);
            }
        }
    }

    void DrawMelee(ActorModel actor, float phase)
    {
        if (phase >= .29f)
            return;
        var forward = actor.transform.forward;
        var right = actor.transform.right;
        if (!actor.TryMeleeLimb(out Vector3 shoulder, out Vector3 tip))
        {
            shoulder = actor.transform.position + Vector3.up * 1.15f;
            tip = shoulder + forward * .54f + right * .12f;
        }

        Vector3 arm = tip - shoulder;
        float reach = Mathf.Clamp(arm.magnitude, .28f, .9f);
        arm = arm.normalized;
        // 拳の位置を終点にして、持ち上げた腕の側へ短い弧を戻す。
        Vector3 swing = Vector3.ProjectOnPlane(Vector3.up * .8f + right * .65f, arm).normalized;
        float fade = 1 - Mathf.SmoothStep(0, 1, (phase - .05f) / .24f);
        Vector3 previous = tip + arm * .055f;
        Color hot = Opacity(Color.Lerp(Amber, Ivory, .7f), fade * .93f);
        Color previousColor = hot;
        for (int i = 1; i <= 6; i++)
        {
            float t = i / 6f;
            float angle = t * (1.18f + .43f * (1 - fade));
            Vector3 next = shoulder + (arm * Mathf.Cos(angle) + swing * Mathf.Sin(angle)) * (reach + .055f);
            Color nextColor = Opacity(Color.Lerp(Amber, Ivory, .7f * (1 - t)), fade * (1 - t));
            Streak(previous, next, .078f * (1 - (i - 1) / 6f), .078f * (1 - t), previousColor, nextColor,
                   soft: true);
            previous = next;
            previousColor = nextColor;
        }
    }

    void DrawDodge(int side, ActorModel actor, float phase)
    {
        if (phase >= .30f)
            return;
        Vector3 motion = frame == null ? -actor.transform.right : dodgeMotion[side];
        if (motion.sqrMagnitude < .001f)
            return;

        Vector3 direction = motion.normalized;
        Vector3 along = Vector3.Cross(Vector3.up, direction);
        Vector3 root = actor.transform.position;
        float age = Mathf.Clamp01(phase / .30f);
        float fade = (1 - age * age) * Mathf.Clamp01(phase / .045f + .38f);
        // 正面からは肩を巻く弧、横からは後ろへ抜ける風に見えるようにする。
        float bodyWidth = Mathf.Clamp(actor.GroundRadius * .55f, .53f, .86f);
        for (int i = 0; i < 4; i++)
        {
            float flank = i % 2 == 0 ? -1 : 1;
            bool low = i >= 2;
            float sweep = low ? .76f : 1.08f;
            float length = low ? .99f : 1.42f;
            Color previousColor = Color.clear;
            Vector3 previous = root;
            float width = 0;
            for (int segment = 0; segment <= 10; segment++)
            {
                float t = segment * .1f;
                float angle = (low ? -.35f : .09f) + (low ? -1 : 1) * (age * .27f + t * sweep);
                float radius = bodyWidth + .15f * Mathf.Sin(t * Mathf.PI) + .18f * age;
                Vector3 point = root + along * (flank * radius * Mathf.Cos(angle)) +
                                Vector3.up * (.97f + radius * Mathf.Sin(angle) + (low ? -.08f : .16f)) +
                                direction * (.19f - length * t * (.62f + age));
                float taper = Mathf.Sin(Mathf.PI * t);
                float nextWidth = (low ? .047f : .071f) * taper * (1.35f - t);
                Color tint = Opacity(new Color(.64f, .92f, 1), fade * (1 - t * t));
                if (segment > 0)
                    Streak(previous, point, width, nextWidth, previousColor, tint, soft: true);
                previous = point;
                previousColor = tint;
                width = nextWidth;
            }
        }

        if (actor.Airborne)
            return;
        Color dust = new Color(.62f, .47f, .28f);
        var view = lens.transform;
        for (int foot = 0; foot < 2; foot++)
        {
            var contact = actor.FootContact(foot);
            if (contact.z <= 0)
                continue;
            Vector3 sole = new Vector3(contact.x, root.y + .06f, contact.y) - direction * (.11f + age * .32f);
            for (int i = 0; i < 3; i++)
            {
                float scatter = i * .16f;
                var particle = sole - direction * (scatter * (1 + age)) +
                               along * ((i - 1) * (.11f + age * .18f)) +
                               Vector3.up * (Mathf.Sin(age * Mathf.PI) * (.12f + scatter));
                float radius = .16f + age * .105f;
                GlowDisc(particle, view.right * (radius * 1.3f), view.up * radius,
                         Opacity(dust, contact.z * fade * (.72f - scatter)));
            }
        }
    }

    void DrawActionEffect(int side, Transform actor, string pose, float phase, float impact)
    {
        Vector3 ground = actor.position;
        Vector3 forward = actor.forward;
        var center = ground + Vector3.up * 1.02f;
        if (pose == "guard")
            DrawGuard(side, center, forward, phase, impact);
        else if (pose == "heal" || pose == "refill")
            DrawRestore(ground, phase, pose == "heal");
        else if (pose == "melee")
            DrawMelee(actors[side], phase);
        else if (pose == "dodge")
            DrawDodge(side, actors[side], phase);
        else if (pose == "charge" || (pose == "ability" && (frame == null || side != enemySide)))
        {
            bool charging = pose == "charge";
            var point = center + forward * .52f;
            if (actors[side].TryMeleeLimb(out _, out var tip))
                point = Vector3.Lerp(point, tip, charging ? .77f : .48f);
            float energy = charging ? Mathf.SmoothStep(0, 1, phase / .46f) : Mathf.Clamp01(phase / .95f);
            float radius =
                charging ? .085f + energy * .135f : .105f + energy * .105f + .012f * Mathf.Sin(phase * 14);
            // ためた弾の芯が手に埋まると、拳の外側まで光が届かない。
            if (charging)
                point += forward * (.66f * radius);
            Color tint = ElementColors[elements[side]];
            var view = lens.transform;
            if (charging)
            {
                const int segments = 14;
                Vector3 horizontal = view.right;
                Vector3 vertical = view.up;
                var violet = new Color(.36f, .16f, .94f);
                var lavender = new Color(.83f, .72f, 1f);
                float strength = .61f + energy * .28f;
                // 奥の手に弾が重なる構えでも、渦の手前側から両手に光が届く。
                Vector3 source = point - view.forward * (1.58f * radius);
                AddPulseLight(source, Color.Lerp(tint, violet, .82f), Mathf.Lerp(.21f, .79f, energy));
                GlowDisc(point, horizontal * (radius * 2.04f), vertical * (radius * 2.04f),
                         Opacity(violet, strength * .74f));
                DrawOrb(point, forward, radius * .64f, tint, null, strength * .75f);

                // 先端へ向かって半径と幅を絞り、光が手元に巻き取られるように見せる。
                for (int arm = 0; arm < 2; arm++)
                {
                    float turn = -phase * 8 + arm * Mathf.PI;
                    Vector3 outer = point + (horizontal * Mathf.Cos(turn) + vertical * Mathf.Sin(turn)) *
                                                (radius * 1.98f);
                    Vector3 inner = outer;
                    Color previous = Opacity(violet, 0);
                    for (int segment = 1; segment <= segments; segment++)
                    {
                        float along = segment / (float)segments;
                        float angle = turn + along * 5.1f;
                        Vector3 ray = horizontal * Mathf.Cos(angle) + vertical * Mathf.Sin(angle);
                        float reach = radius * Mathf.Lerp(1.98f, .46f, along);
                        float width = radius * .48f * Mathf.Sin(along * Mathf.PI);
                        Vector3 nextOuter = point + ray * (reach + width * .5f);
                        Vector3 nextInner = point + ray * (reach - width * .5f);
                        Color ribbon =
                            Opacity(Color.Lerp(violet, lavender, arm == 0 ? along : .47f + along * .53f),
                                    strength * Mathf.Clamp01(along * 6) * (1 - along * .34f));
                        EffectQuad(inner, outer, nextOuter, nextInner, previous, ribbon);
                        inner = nextInner;
                        outer = nextOuter;
                        previous = ribbon;
                    }
                }
            }
            else
            {
                AddPulseLight(point, tint, Mathf.Lerp(.17f, .66f, energy));
                DrawOrb(point, forward, radius, tint, null, .73f + energy * .25f);
                FieldRing(point, view.right, view.up, radius * 1.36f, radius * .31f, phase * 4, 3,
                          Opacity(tint, .89f));
            }
            int count = charging ? 9 : 3;
            for (int i = 0; i < count; i++)
            {
                float cycle = Mathf.Repeat(phase * (1.38f + i * .057f) + i * .381966f, 1);
                float angle = phase * 2.5f + i * 2.39996f + cycle * cycle * 2.9f;
                Vector3 ray = view.right * Mathf.Cos(angle) + view.up * Mathf.Sin(angle);
                float reach = radius * (2.9f - 2.45f * cycle);
                var spark = point + ray * reach + view.forward * (radius * Mathf.Sin(angle * .5f) * .49f);
                float previousAngle = angle - .15f - cycle * .36f;
                Vector3 previousRay =
                    view.right * Mathf.Cos(previousAngle) + view.up * Mathf.Sin(previousAngle);
                var tail = spark - ray * reach + previousRay * (reach + radius * .42f);
                float fade = Mathf.Sin(Mathf.PI * cycle) * (.46f + energy * .46f);
                Color hot = Opacity(Color.Lerp(tint, Ivory, .63f), fade);
                Streak(spark, tail, .015f, .003f, hot, Opacity(tint, 0), soft: true);
                if (i % 3 == 0)
                    GlowDisc(spark, view.right * .036f, view.up * .036f, hot);
            }
        }

        DrawImpact(side, impact);
    }
}
}
