using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Paramon
{
public sealed partial class Stage
{
    const float ImpactDuration = .31f;
    const float ProjectileHeight = 1.06f;
    const int ShellSides = 12;
    static readonly Color Fire = new Color(1f, .29f, .07f);
    static readonly Color Ice = new Color(.16f, .72f, 1f);
    static readonly Color Lightning = new Color(.66f, .35f, 1f);
    static readonly Color GuardInk = new Color(.05f, .34f, .45f);
    static readonly Color GuardLight = new Color(.32f, .91f, 1f);
    static readonly Color Amber = new Color(1f, .75f, .28f);
    static readonly Color HealLight = new Color(.38f, 1f, .55f);
    static readonly Color Ivory = new Color(1f, .96f, .81f);
    static readonly Color[] ElementColors = { Fire, Ice, Lightning };
    static readonly Vector3[] ShellRing = MakeRing();

    readonly List<Vector3> effectVertices = new List<Vector3>(2048);
    readonly List<Color> effectColors = new List<Color>(2048);
    readonly List<int> effectTriangles = new List<int>(4096);
    readonly Vector3[] impactPoints = new Vector3[2];
    readonly Vector3[] impactDirections = new Vector3[2];
    readonly bool[] guardedImpacts = new bool[2];
    Mesh effectMesh;
    Material effectMaterial;
    MeshRenderer effectRenderer;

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
        effectMesh.SetTriangles(effectTriangles, 0);
        effectRenderer.enabled = true;
    }

    void OnDestroy()
    {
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

    void EffectVertex(Vector3 point, Color tint)
    {
        effectVertices.Add(point);
        effectColors.Add(tint);
    }

    void EffectTriangle(int a, int b, int c)
    {
        effectTriangles.Add(a);
        effectTriangles.Add(b);
        effectTriangles.Add(c);
    }

    void EffectQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color head, Color tail)
    {
        int start = effectVertices.Count;
        EffectVertex(a, head);
        EffectVertex(b, head);
        EffectVertex(c, tail);
        EffectVertex(d, tail);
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

    void FieldRing(Vector3 center, float radius, float width, float turn, int arcs, Color tint)
    {
        for (int arc = 0; arc < arcs; arc++)
        {
            float angle = turn + arc * (2 * Mathf.PI / arcs);
            float step = 2 * Mathf.PI / (arcs * 5);
            for (int i = 0; i < 4; i++)
            {
                float a = angle + i * step;
                var from = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var to = new Vector3(Mathf.Cos(a + step), 0, Mathf.Sin(a + step));
                var outer = Opacity(tint, 0);
                EffectQuad(center + from * (radius - width), center + to * (radius - width),
                           center + to * radius, center + from * radius, tint, outer);
            }
        }
    }

    void DrawOrb(Vector3 point, Quaternion facing, float radius, Color color, float phase)
    {
        int shell = effectVertices.Count;
        const int bands = 6;
        for (int row = 0; row <= bands; row++)
        {
            float latitude = row * (Mathf.PI / bands);
            float wide = Mathf.Sin(latitude);
            float z = Mathf.Cos(latitude) * 1.08f;
            for (int i = 0; i < ShellSides; i++)
            {
                float wave = Mathf.Sin(phase + i * 2.62f + row * 1.3f);
                var tube = ShellRing[i] * wide;
                tube.z = z;
                float split = .55f + .45f * wave;
                Color tint = Color.Lerp(color, Ivory, split * .48f);
                EffectVertex(point + facing * tube * radius, Opacity(tint, (.14f + .3f * split) * wide));
                if (row == bands)
                    continue;
                int a = shell + row * ShellSides + i;
                int b = shell + row * ShellSides + (i + 1) % ShellSides;
                EffectTriangle(a, b, b + ShellSides);
                EffectTriangle(a, b + ShellSides, a + ShellSides);
            }
        }

        // 4面の芯を球殻に収め、発光の面積を抑える。
        int core = effectVertices.Count;
        for (int i = 0; i < 4; i++)
            EffectVertex(point + facing * ShellRing[i * 3] * (radius * .53f), Opacity(color, .86f));
        EffectVertex(point + facing * Vector3.forward * (radius * .88f), Opacity(Ivory, 1));
        EffectVertex(point + facing * Vector3.back * (radius * .62f), Opacity(Ivory, .8f));
        for (int i = 0; i < 4; i++)
        {
            int next = core + (i + 1) % 4;
            EffectTriangle(core + i, next, core + 4);
            EffectTriangle(next, core + i, core + 5);
        }
    }

    void DrawProjectiles()
    {
        float travel = Mathf.Clamp01((ActionTime - frameStarted) / frameDuration);
        for (int i = 0; i < frame.Projectiles.Count; i++)
        {
            var shot = frame.Projectiles[i];
            var end = new Vector3(shot.X, ProjectileHeight, shot.Z);
            var origin = projectileOrigins[i];
            Vector3 point = Vector3.Lerp(origin, end, travel);
            Vector3 velocity = end - origin;
            float speed = velocity.magnitude;
            Color tint = ElementColors[(int)shot.Element];
            float phase = ActionTime * 19 + (int)shot.Element * 2.3f;
            var rotation = speed > .001f ? Quaternion.LookRotation(velocity) : Quaternion.identity;

            if (speed > .001f)
            {
                float length = Mathf.Min(speed * .68f, 1f);
                Vector3 forward = rotation * Vector3.forward;
                for (int strip = 0; strip < 3; strip++)
                {
                    Vector3 radial = rotation * ShellRing[strip * 4];
                    Vector3 tangent = Vector3.Cross(forward, radial);
                    Vector3 shoulder = point - forward * .09f + radial * .125f;
                    Vector3 elbow = point - forward * (length * .45f) + radial * .071f;
                    Vector3 back = point - forward * length + radial * .02f;
                    EffectQuad(shoulder - tangent * .068f, shoulder + tangent * .068f,
                               elbow + tangent * .038f, elbow - tangent * .038f, Opacity(tint, .52f),
                               Opacity(tint, .32f));
                    EffectTip(back, elbow - tangent * .038f, elbow + tangent * .038f, Opacity(tint, 0),
                              Opacity(Color.Lerp(tint, Ivory, .32f), .44f));
                }
            }

            DrawOrb(point, rotation * Quaternion.Euler(0, 0, phase * 14), .2f, tint, phase);
        }
    }

    // 調整の実演も本戦と同じ弾の形を使う。
    void Glow(Vector3 point, Vector3 scale, int tint,
              Quaternion rotation) => DrawOrb(point, rotation, scale.x * .5f, ElementColors[tint],
                                              ActionTime * 19);

    void RecordImpact(int side, bool guarded, bool playerOwned)
    {
        Vector3 center = targets[side] + Vector3.up * ProjectileHeight;
        var direction = directions[side] * Vector3.forward;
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
                }
            }

        lastImpact[side] = ActionTime;
        guardedImpacts[side] = guarded;
        impactDirections[side] = direction;
        impactPoints[side] = center + direction * (guarded ? .62f : .37f);
    }

    void DrawImpact(int side, float age)
    {
        if (age < 0 || age >= ImpactDuration)
            return;
        Vector3 point = impactPoints[side];
        Vector3 direction = impactDirections[side];
        bool guarded = guardedImpacts[side];
        Color tint = guarded ? GuardLight : Amber;
        float fade = 1 - age / ImpactDuration;
        float distance = 1 - fade * fade;
        if (age < .1f)
        {
            float flash = age / .1f;
            DrawOrb(point, Quaternion.LookRotation(direction), (.23f + flash * .12f) * (1 - flash), tint,
                    age * 40);
        }

        Vector3 right = Vector3.Cross(Vector3.up, direction);
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 2.4f + (side == 0 ? 0 : .6f);
            Vector3 spread = right * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
            Vector3 velocity = spread * (.53f + (i % 4) * .16f) + direction * (guarded ? .37f : .15f);
            var tip = point + velocity * (.06f + distance * (guarded ? .52f : .86f)) +
                      Vector3.down * (age * age * 2.3f);
            var tail = tip - velocity * (.26f * fade + .04f);
            var cross = Vector3.Cross(velocity, spread * .6f + Vector3.up).normalized * (.042f * fade);
            Color hot = Opacity(Color.Lerp(tint, Ivory, fade * .7f), fade * .94f);
            Color ember = Opacity(tint, fade * .22f);
            EffectTip(tip, tail + cross, tail - cross, hot, ember);
            var turn = Vector3.Cross(velocity, cross).normalized * (.032f * fade);
            EffectTip(tip, tail + turn, tail - turn, hot, ember);
        }

        if (!guarded)
        {
            var ground = new Vector3(point.x, .045f, point.z);
            FieldRing(ground, .18f + distance * .93f, .12f * fade, .4f, 4, Opacity(Amber, .66f * fade));
        }
    }

    void DrawGuard(Transform actor, Vector3 center, float phase, float impact, bool guarded)
    {
        float arrive = Mathf.SmoothStep(.76f, 1, phase / .10f);
        float flare = guarded ? Mathf.Clamp01(1 - impact / .16f) : 0;
        Vector3 forward = actor.forward;
        Vector3 right = actor.right;
        Vector3 basePoint = center + forward * .52f;
        Vector3 peak = basePoint + forward * (.19f + flare * .055f);
        Color edge = Opacity(Color.Lerp(GuardLight, Ivory, flare), .85f);
        Color inner = Opacity(GuardLight, .34f + flare * .3f);
        for (int i = 0; i < 6; i++)
        {
            int current = (i * 2 + 1) % ShellSides;
            var a = ShellRing[current];
            var b = ShellRing[(current + 2) % ShellSides];
            Vector3 from = (right * (a.x * .67f) + Vector3.up * (a.y * .84f)) * arrive;
            Vector3 to = (right * (b.x * .67f) + Vector3.up * (b.y * .84f)) * arrive;

            EffectQuad(basePoint + from, basePoint + to, peak + to * .8f, peak + from * .8f,
                       Opacity(GuardInk, .68f), edge);
            EffectQuad(peak + from * .8f, peak + to * .8f, peak + to * .62f, peak + from * .62f, edge,
                       Opacity(GuardLight, .08f));

            var bend = peak + forward * .05f;
            EffectQuad(peak + from * .62f, peak + to * .62f, bend + to * .11f, bend + from * .11f,
                       Opacity(GuardInk, .21f + flare * .1f), inner);
        }
    }

    void DrawRestore(Vector3 ground, float phase, bool heal)
    {
        Color tint = heal ? HealLight : Amber;
        float appear = Mathf.Clamp01(phase * 8);
        float circle = phase * (heal ? .8f : -1.25f);
        FieldRing(ground + Vector3.up * .07f, .73f, .14f, circle, heal ? 3 : 6, Opacity(tint, appear * .84f));
        for (int i = 0; i < 6; i++)
        {
            float progress = Mathf.Repeat(phase * (heal ? .84f : 1.1f) + i / 6f, 1);
            float fade = Mathf.Sin(progress * Mathf.PI) * appear;
            float angle = i * 2.39996f + circle;
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            var across = Vector3.Cross(Vector3.up, radial) * .085f;
            var up = Vector3.up * .085f;
            float height = heal ? .21f + progress * 1.63f : .35f + (1 - progress) * 1.43f;
            var point = ground + radial * (heal ? .64f : .79f - progress * .41f) + Vector3.up * height;
            Color solid = Opacity(Color.Lerp(tint, Ivory, .32f), fade);
            if (heal)
            {
                EffectQuad(point - across - up * .32f, point + across - up * .32f, point + across + up * .32f,
                           point - across + up * .32f, solid, solid);
                EffectQuad(point - across * .32f - up, point + across * .32f - up, point + across * .32f + up,
                           point - across * .32f + up, solid, solid);
            }
            else
            {
                EffectQuad(point + up, point + across, point - up, point - across, solid,
                           Opacity(tint, fade * .45f));
            }
        }
    }

    void DrawActionEffect(int side, Transform actor, string pose, float phase, float impact)
    {
        var center = actor.position + Vector3.up * 1.02f;
        if (pose == "guard")
            DrawGuard(actor, center, phase, impact, guardedImpacts[side]);
        else if (pose == "heal" || pose == "refill")
            DrawRestore(actor.position, phase, pose == "heal");
        else if (pose == "charge" || pose == "ability")
        {
            var point = center + actor.forward * .56f;
            float energy = Mathf.Clamp01(phase / .95f);
            var rotation = Quaternion.Euler(phase * 155, phase * 80, 20);
            DrawOrb(point, rotation, .11f + energy * .22f, ElementColors[elements[side]], phase * 21);
        }

        DrawImpact(side, impact);
    }
}
}
