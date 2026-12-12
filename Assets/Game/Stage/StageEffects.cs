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
        Vector3 front = point + forward * (radius * 1.65f);
        Vector3 back = point - forward * (radius * 1.56f);
        Vector3 near = point + forward * (radius * .85f);
        Vector3 far = point - forward * (radius * .88f);
        Color edge = Opacity(new Color(.81f, .97f, 1), opacity * .79f);
        Color end = Opacity(Ice, opacity * .7f);
        float viewAlong = Vector3.Dot(forward, towardCamera);
        for (int i = 0; i < sides; i++)
        {
            float a = (i + .22f) * (2 * Mathf.PI / sides);
            float b = a + 2 * Mathf.PI / sides;
            Vector3 normalA = vertical * Mathf.Cos(a) + side * Mathf.Sin(a);
            Vector3 normalB = vertical * Mathf.Cos(b) + side * Mathf.Sin(b);
            float facing = Vector3.Dot(normalA + normalB, towardCamera);
            Vector3 from = normalA * (radius * .76f);
            Vector3 to = normalB * (radius * .76f);
            Color facet =
                Opacity(Color.Lerp(Ice, new Color(.08f, .28f, .46f), (i % 3) * .39f), opacity * .42f);
            var highlight = facing > .7f ? edge : end;
            if (facing > 0)
            {
                EffectQuad(near + from, near + to, far + to, far + from, facet,
                           Opacity(facet, facet.a * .74f));
                Streak(far + from, near + from, .012f, .013f, end, highlight);
                if (Vector3.Dot(normalB, towardCamera) < .48f)
                    Streak(far + to, near + to, .012f, .013f, end, edge);
            }
            if (facing + viewAlong * 1.3f > 0)
            {
                EffectTip(front, near + from, near + to, end, facet);
                Streak(near + from, front, .013f, .006f, highlight, end);
            }
            if (facing - viewAlong * 1.3f > 0)
            {
                EffectTip(back, far + to, far + from, end, facet);
                Streak(far + from, back, .011f, .006f, highlight, end);
            }
        }
    }

    void DrawLightningCore(Vector3 point, Vector3 across, Vector3 up, float radius, float opacity)
    {
        var root = point + across * (radius * 1.07f);
        var knee = point + across * (radius * .17f) + up * (radius * .48f);
        var split = point + across * (radius * .08f) - up * (radius * .15f);
        var hot = Opacity(Color.Lerp(Lightning, Ivory, .88f), opacity);
        var cold = Opacity(Color.Lerp(Lightning, Ivory, .51f), opacity * .79f);
        GlowDisc(knee, across * radius * .81f, up * radius * .83f, Opacity(Lightning, opacity * .64f));
        Streak(root, knee, radius * .065f, radius * .125f, cold, hot);
        Streak(knee + up * (radius * .09f), split - up * (radius * .09f), radius * .104f, radius * .094f, hot,
               hot);
        for (int branch = 0; branch < 2; branch++)
        {
            float sign = branch == 0 ? 1 : -1;
            var bend = point - across * (radius * .77f) + up * (radius * .49f * sign);
            var tip = point - across * (radius * (branch == 0 ? 1.54f : 1.29f)) +
                      up * (radius * (branch == 0 ? .32f : -.16f));
            Streak(split, bend, radius * .108f, radius * .071f, hot, cold);
            Streak(bend, tip, radius * .075f, radius * .015f, cold, Opacity(cold, opacity * .40f));
        }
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
        GlowDisc(point, cameraRight * (radius * 1.65f), cameraUp * (radius * 1.65f),
                 Opacity(tint, opacity * (element == BattleElement.Ice ? .34f : .51f)));

        switch (element)
        {
        case BattleElement.Fire:
            GlowDisc(point - across * (radius * .27f), across * (radius * 1.33f),
                     perpendicular * (radius * 1.08f), Opacity(Fire, opacity * .92f));
            GlowDisc(point + across * (radius * .22f), cameraRight * (radius * .73f),
                     cameraUp * (radius * .73f), Opacity(Ivory, opacity * .98f));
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
        int segments = element == BattleElement.Fire ? 7 : 5;
        Color tint = ElementColors[(int)element];
        var up = Vector3.up;
        var side = Vector3.Cross(up, forward).normalized;
        float time = ActionTime * 8;
        float visibility = Mathf.Clamp01(length * 3);
        for (int strip = 0; strip < 2; strip++)
        {
            Vector3 previous = point;
            Vector3 previousWidth = up * .075f;
            Color previousColor = Opacity(Color.Lerp(tint, Ivory, .42f), .81f * visibility);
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
                    float angle = t * 9 - time + strip * Mathf.PI;
                    axis = up * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                    sway = Mathf.Sin(t * Mathf.PI) * .27f;
                    width = (.18f + .12f * t) * (1 - t);
                    break;
                case BattleElement.Ice:
                    axis = (up + side * (offset * .52f)).normalized;
                    sway = offset * t * (.12f - .05f * t);
                    width = .058f * (1 - t * .8f);
                    break;
                default:
                    axis = (up + side * (offset * .65f)).normalized;
                    sway = (i % 2 == 0 ? -.7f : 1) * offset * t * .19f;
                    width = .071f * (1 - t * .66f);
                    break;
                }
                Vector3 next = point - forward * (length * t) + axis * (sway * visibility);
                Vector3 across = axis * width;
                var color = Opacity(Color.Lerp(tint, Ivory, (1 - t) * .53f), (1 - t) * .76f * visibility);
                EffectQuad(previous - previousWidth, previous + previousWidth, next + across, next - across,
                           previousColor, color, soft: true);
                if (element == BattleElement.Fire && i > 1 && i < segments && (i + strip) % 3 == 0)
                {
                    Vector3 ember = next + axis * (.095f + .08f * t);
                    Color hot = Opacity(Color.Lerp(Fire, Ivory, .72f), (1 - t * .57f) * visibility);
                    Streak(ember - forward * .09f, ember, .012f, .029f, Opacity(hot, 0), hot);
                }
                previous = next;
                previousWidth = across;
                previousColor = color;
            }
        }

        // 弾から離れた後流を先に広げ、細い筋が後ろへ抜けるようにする。
        for (int i = 0; i < 6; i++)
        {
            float cycle = Mathf.Repeat(ActionTime * (2.7f + i * .11f) + i * .381966f, 1);
            float t = .15f + cycle * .85f;
            float angle = i * 2.39996f + cycle * (element == BattleElement.Fire ? 2.1f : .65f);
            Vector3 radial = up * Mathf.Cos(angle) + side * Mathf.Sin(angle);
            float reach = (.07f + cycle * cycle * .28f) * visibility;
            Vector3 head = point - forward * (length * t) + radial * reach;
            Vector3 tail = head - forward * (length * (.08f + .13f * cycle)) + radial * (.045f * cycle);
            float fade = Mathf.Sin(cycle * Mathf.PI) * visibility;
            Color hot = Opacity(Color.Lerp(tint, Ivory, .37f), fade * .56f);
            Streak(head, tail, .017f * fade, .003f, hot, Opacity(tint, 0), soft: true);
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
        float contact = guarded && facing > .55f ? Mathf.Lerp(.53f, .89f, facing * facing) : .37f;
        impactPoints[side] = center + direction * contact;
    }

    void DrawImpact(int side, float age)
    {
        if (age < 0 || age >= ImpactDuration)
            return;
        Vector3 point = impactPoints[side];
        Vector3 direction = impactDirections[side];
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
            DrawOrb(point, direction, .14f + .13f * (1 - flash), tint, null, flash);
        }

        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        var view = lens.transform;
        FieldRing(point + direction * .025f, right, Vector3.up, .09f + distance * (guarded ? .48f : .32f),
                  .085f * fade, .42f, guarded ? 3 : 2,
                  Opacity(Color.Lerp(tint, Ivory, .55f), fade * (guarded ? .95f : .65f)));
        int sparks = guarded ? 11 : 15;
        for (int i = 0; i < sparks; i++)
        {
            float angle = i * 2.39996f + side * .6f;
            Vector3 spread = right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
            float speed = 1.25f + (i % 7) * .39f;
            Vector3 velocity = spread * speed + direction * (guarded ? 1.42f : .60f + (i % 3) * .34f);
            float gravity = guarded ? 2.9f : 7.4f;
            float ageTail = Mathf.Max(0, age - (.028f + (i % 4) * .014f));
            Vector3 tip = point + velocity * age + Vector3.down * (.5f * gravity * age * age);
            Vector3 tail = point + velocity * ageTail + Vector3.down * (.5f * gravity * ageTail * ageTail);
            float intensity = Mathf.Pow(fade, 1.05f + (i % 5) * .22f);
            float width = (.015f + (i % 3) * .008f) * fade;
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
        const int bands = 5;
        float arrive = Mathf.SmoothStep(.53f, 1, phase / .11f);
        bool guarded = guardedImpacts[side];
        float flare = guarded && impact >= 0 ? Mathf.Clamp01(1 - impact / .20f) : 0;
        float reflectionRadius = .045f + .93f * (1 - flare);
        // 着弾の反射が消えてから球面の反射を戻す。
        float light = guarded && impact >= 0 ? Mathf.Clamp01((impact - ImpactLightDuration) / .06f) : 1;
        AddPulseLight(center + forward * .65f, GuardLight, .23f * arrive * light);
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        int start = effectVertices.Count;
        for (int row = 0; row <= bands; row++)
        {
            float latitude = (.03f + .97f * row / bands) * Mathf.PI * .5f;
            float spread = Mathf.Sin(latitude) * (.82f + arrive * .18f);
            float depth = .43f + Mathf.Cos(latitude) * .46f;
            float rim = row == bands ? .81f : row == bands - 1 ? .27f : .065f;
            for (int i = 0; i < ShellSides; i++)
            {
                Vector3 radial = ShellRing[i];
                Vector3 offset = right * (radial.x * .66f) + Vector3.up * (radial.y * .78f);
                float highlight = row == bands ? Mathf.Max(0, radial.y + radial.x * .23f) : 0;
                Vector3 surface = center + offset * spread + forward * depth;
                float reflection = 0;
                if (flare > 0)
                {
                    float distance = Vector3.Distance(surface, impactPoints[side]);
                    reflection = flare * Mathf.Clamp01(1 - Mathf.Abs(distance - reflectionRadius) / .24f);
                    reflection *= reflection;
                }
                Color tint = Color.Lerp(GuardLight, Ivory, .32f * highlight + .50f * reflection);
                EffectVertex(surface, Opacity(tint, Mathf.Min(.92f, rim + reflection * .39f) * arrive));
                if (row == bands)
                    continue;
                int a = start + row * ShellSides + i;
                int b = start + row * ShellSides + (i + 1) % ShellSides;
                EffectTriangle(a, b, b + ShellSides);
                EffectTriangle(a, b + ShellSides, a + ShellSides);
            }
        }

        float rotation = .38f + .18f * Mathf.Sin(phase * 2.6f);
        FieldRing(center + forward * .71f, right * .91f, Vector3.up * 1.10f, .51f, .035f, rotation, 3,
                  Opacity(GuardLight, arrive * (.42f + flare * .28f)));
    }

    void DrawRestore(Vector3 ground, float phase, bool heal)
    {
        Color tint = heal ? HealLight : Amber;
        float appear = Mathf.Clamp01(phase * 8);
        float circle = phase * (heal ? .7f : -1.1f);
        var floor = ground + Vector3.up * .07f;
        FieldRing(floor, Vector3.right, Vector3.forward, .77f, .11f, circle, heal ? 2 : 5,
                  Opacity(tint, appear * .86f));
        var view = lens.transform;
        int count = heal ? 5 : 6;
        for (int i = 0; i < count; i++)
        {
            float progress = Mathf.Repeat(phase * (heal ? .73f : .92f) + i / (float)count, 1);
            float fade = Mathf.Sin(progress * Mathf.PI) * appear;
            float angle = i * 2.39996f + circle;
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            float height = heal ? .22f + progress * 1.56f : .33f + (1 - progress) * 1.43f;
            var point = ground + radial * (heal ? .72f : .83f - progress * .36f) + Vector3.up * height;
            var across = view.right * .106f;
            var up = view.up * .106f;
            var trail = point;
            float angularSpeed = heal ? .65f : 1.65f;
            for (int segment = 1; segment <= 4; segment++)
            {
                float behind = segment * .047f;
                float previousAngle = angle - behind * angularSpeed;
                var previousRadial = new Vector3(Mathf.Cos(previousAngle), 0, Mathf.Sin(previousAngle));
                float previousHeight = height + behind * (heal ? -1.36f : 1.64f);
                float reach = heal ? .72f : .83f - (progress - behind) * .36f;
                var next = ground + previousRadial * reach + Vector3.up * previousHeight;
                Color start = Opacity(tint, fade * .69f * (1 - (segment - 1) / 4f));
                Color end = Opacity(tint, fade * .69f * (1 - segment / 4f));
                Streak(trail, next, .039f - (segment - 1) * .008f, .039f - segment * .008f, start, end,
                       soft: true);
                trail = next;
            }
            GlowDisc(point, across * 1.55f, up * 1.55f, Opacity(tint, fade * .6f));
            Color solid = Opacity(Color.Lerp(tint, Ivory, .55f), fade);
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
        Color streak = Opacity(new Color(.88f, .93f, .98f), fade * .88f);
        for (int i = 0; i < 4; i++)
        {
            float flank = i % 2 == 0 ? -.49f : .49f;
            var head =
                root + along * flank + Vector3.up * (.43f + i * .21f) - direction * (.42f + (i % 3) * .12f);
            var tail = head - direction * (.30f + (i % 3) * .14f);
            Streak(tail, head, .015f, .042f, Opacity(streak, 0), streak, soft: true);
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
