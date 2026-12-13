using Paramon.Battle;
using UnityEngine;

namespace Paramon
{
public sealed partial class Stage
{
    const float AttackFloor = .065f;
    const float EnemyReleaseMemory = 1.15f;
    static readonly Color WarningLight = new Color(1, .51f, .13f);
    static readonly Color StoneDust = new Color(1, .59f, .23f);
    static readonly Color Venom = new Color(.66f, 1, .22f);
    static readonly Color Ink = new Color(.21f, .11f, .52f);
    static readonly Color Mint = new Color(.21f, 1, .76f);
    static readonly Color Rose = new Color(1, .32f, .61f);
    static readonly Color Sky = new Color(.58f, .89f, 1);
    static readonly Color[] EnemyLights = { StoneDust, Ivory, Fire,      HealLight, Rose,      Amber,
                                            Ice,       Sky,   Amber,     Lightning, Rose,      Lightning,
                                            Mint,      Venom, HealLight, Venom,     Amber,     Sky,
                                            Ink,       Ice,   Fire,      StoneDust, Lightning, Rose,
                                            Venom,     Ivory, Mint,      HealLight, Sky,       Amber };

    void PoseEnemy(ActorModel actor, float phase, float jolt, float dodgeSide)
    {
        float released = enemyRelease - posesSince[enemySide];
        float sinceRelease = ActionTime - enemyRelease;
        if (sinceRelease < 0 || (released < 0 && poses[enemySide] == "ability"))
        {
            actor.Pose("charge", phase, jolt, dodgeSide);
            return;
        }

        bool moving = (nextPositions[enemySide] - targets[enemySide]).sqrMagnitude > .0025f;
        var attacks = frame.EnemyAttacks;
        for (int i = 0; i < (attacks?.Count ?? 0); i++)
        {
            BattleAttack attack = attacks[i];
            if (attack.ModelIndex == 17 && attack.Phase == BattleAttackPhase.Active)
            {
                float spin = 720 * sinceRelease;
                actor.transform.rotation *= Quaternion.Euler(0, spin, 0);
                actor.Pose("charge", .4f, jolt, dodgeSide);
                return;
            }
        }
        actor.Pose(moving && frame.EnemyHeight < .12f ? "run" : "ability", sinceRelease, jolt, dodgeSide);
    }

    static Vector3 FieldPoint(float x, float z) => new Vector3(x, AttackFloor, z);

    static Vector3 SweepDirection(Vector3 forward, Vector3 side,
                                  float angle) => forward * Mathf.Cos(angle) + side * Mathf.Sin(angle);

    void GroundLine(Vector3 a, Vector3 b, Vector3 side, float width, Color color)
    {
        Vector3 offset = side * width;
        EffectQuad(a - offset, a + offset, b + offset, b - offset, color, color);
    }

    void GroundBand(Vector3 center, float inner, float outer, Color color)
    {
        for (int i = 0; i < ShellSides; i++)
        {
            Vector3 a = ShellRing[i];
            Vector3 b = ShellRing[(i + 1) % ShellSides];
            a = new Vector3(a.x, 0, a.y);
            b = new Vector3(b.x, 0, b.y);
            EffectQuad(center + a * inner, center + a * outer, center + b * outer, center + b * inner, color,
                       color);
        }
    }

    void AttackWarning(BattleAttack attack, Vector3 start, Vector3 end, Vector3 forward, Vector3 side,
                       float age, float opacity)
    {
        float width = attack.Radius;
        float flow = Mathf.Repeat(age * 2.1f, 1);
        Color tint = Color.Lerp(WarningLight, Ivory, .21f + .16f * Mathf.Sin(age * 27));
        Color line = Opacity(tint, .83f * opacity);
        Color fill = Opacity(WarningLight, .19f * opacity);
        float border = Mathf.Min(.055f, width * .35f);

        switch (attack.Shape)
        {
        case BattleAttackShape.Line:
            GroundLine(start, end, side, width, fill);
            GroundLine(start + side * width, end + side * width, side, border, line);
            GroundLine(start - side * width, end - side * width, side, border, line);
            Vector3 marker = Vector3.Lerp(start, end, .12f + flow * .83f);
            EffectTip(marker + forward * .25f, marker - side * width, marker + side * width, line, fill);
            break;
        case BattleAttackShape.Cone:
            Vector3 left = end - side * width;
            Vector3 right = end + side * width;
            EffectTip(start, left, right, fill, fill);
            GroundLine(start, left, Vector3.Cross(Vector3.up, (left - start).normalized), border, line);
            GroundLine(start, right, Vector3.Cross(Vector3.up, (right - start).normalized), border, line);
            GroundLine(left, right, forward, border, line);
            float wave = .2f + .8f * flow;
            Vector3 tip = Vector3.Lerp(start, end, wave);
            GroundLine(tip - side * width * wave, tip + side * width * wave, forward, border,
                       Opacity(tint, .54f * opacity));
            break;
        case BattleAttackShape.Circle:
        case BattleAttackShape.Ring:
            float inner = attack.InnerRadius;
            GroundBand(end, inner, width, fill);
            GroundBand(end, width - border, width, line);
            if (inner > 0)
                GroundBand(end, inner, inner + border, line);
            float ring = Mathf.Lerp(width - border, inner + border, flow);
            FieldRing(end, Vector3.right, Vector3.forward, ring, Mathf.Min(ring, .09f), age * 2.4f, 4, line);
            break;
        }
    }

    void DrawEnemyAttacks(float progress)
    {
        var attacks = frame.EnemyAttacks;
        if (attacks == null)
            return;

        float clock = ActionTime;
        float phase = Mathf.Max(0, clock - posesSince[enemySide]);
        float tick = Mathf.Clamp01((clock - frameStarted) / frameDuration);
        for (int i = 0; i < attacks.Count; i++)
        {
            BattleAttack attack = attacks[i];
            Vector3 start = FieldPoint(attack.FromX, attack.FromZ);
            Vector3 end = FieldPoint(attack.X, attack.Z);
            Vector3 forward = end - start;
            forward =
                forward.sqrMagnitude > .0001f ? forward.normalized : directions[enemySide] * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            if (attack.Phase == BattleAttackPhase.Warning)
            {
                AttackWarning(attack, start, end, forward, side, phase, attack.ModelIndex == 14 ? .86f : 1);
                if (attack.ModelIndex == 4 && clock - enemyRelease < .98f && enemyRelease >= 0)
                    DrawSeed(end, clock, false);
                else if (attack.ModelIndex == 14 && start != end)
                    DrawVenomArc(attack, start, end, progress);
                else if (attack.ModelIndex == 23)
                    DrawMagneticPull(end, attack.Radius, clock);
                else if (frame.EnemyHidden && attack.ModelIndex == 20)
                    DrawSharkWake(start, end, forward, side, tick);
                else if (frame.EnemyHidden && attack.ModelIndex == 27)
                    FieldRing(end + Vector3.up * .19f, Vector3.right, Vector3.forward, .53f, .14f, clock * 8,
                              3, Opacity(Mint, .91f));
                continue;
            }

            DrawEnemyStrike(attack, start, end, forward, side, clock, tick, progress);
        }
    }

    Vector3 MovingAttackPoint(BattleAttack current, Vector3 point, float progress, bool useOrigin = false)
    {
        var following = nextFrame?.EnemyAttacks;
        if (following == null)
            return point;

        float nearest = 1.35f * 1.35f;
        Vector3 result = point;
        for (int i = 0; i < following.Count; i++)
        {
            BattleAttack next = following[i];
            if (next.Phase != current.Phase || next.Shape != current.Shape ||
                next.ModelIndex != current.ModelIndex || next.Radius != current.Radius)
                continue;
            // 動く線の始点は、次の刻みが同じ弾かを照合するために使う。
            Vector3 position = useOrigin ? FieldPoint(next.FromX, next.FromZ) : FieldPoint(next.X, next.Z);
            position.y += next.Height;
            if (!useOrigin && next.Shape == BattleAttackShape.Line &&
                (next.FromX != current.X || next.FromZ != current.Z))
                continue;
            float distance = (position - point).sqrMagnitude;
            if (distance < nearest)
            {
                nearest = distance;
                result = position;
            }
        }
        return Vector3.Lerp(point, result, progress);
    }

    void Bolt(Vector3 start, Vector3 end, Vector3 side, float width, Color tint, float seed)
    {
        Vector3 previous = start;
        for (int i = 1; i <= 5; i++)
        {
            Vector3 next = Vector3.Lerp(start, end, i / 5f);
            if (i < 5)
                next += side * (Mathf.Sin(seed + i * 9.31f) * width * 3);
            Streak(previous, next, width * 2.1f, width * 2.1f, Opacity(tint, .66f), Opacity(tint, .54f),
                   true);
            Color core = Opacity(Color.Lerp(tint, Ivory, .72f), .9f);
            Streak(previous, next, width * .50f, width * .44f, core, core);
            previous = next;
        }
    }

    void Lance(Vector3 start, Vector3 end, float width, Color tint, float alpha = 1)
    {
        Streak(start, end, width, width * .62f, Opacity(tint, alpha * .8f), Opacity(tint, alpha * .62f),
               true);
        Color core = Opacity(Color.Lerp(tint, Ivory, .75f), alpha);
        Streak(start, end, width * .22f, width * .18f, core, core);
    }

    void Petal(Vector3 root, Vector3 tip, Vector3 side, float width, Color tint)
    {
        Vector3 fold = Vector3.Lerp(root, tip, .42f);
        Color rim = Opacity(tint, .64f);
        Color lit = Opacity(Color.Lerp(tint, Ivory, .55f), .91f);
        EffectTip(tip, fold + side * width, fold, lit, rim);
        EffectTip(root, fold, fold + side * width, Opacity(tint, .22f), rim);
        EffectTip(tip, fold, fold - side * width, lit, Opacity(tint, .39f));
        EffectTip(root, fold - side * width, fold, Opacity(tint, .15f), rim);
    }

    void DrawSeed(Vector3 floor, float clock, bool bloomed)
    {
        GroundBand(floor, bloomed ? 1.03f : .22f, bloomed ? 1.25f : .3f, Opacity(HealLight, .77f));
        float opening = bloomed ? .98f : .23f + .07f * Mathf.Sin(clock * 19);
        var root = floor + Vector3.up * .04f;
        for (int i = 0; i < 5; i++)
        {
            var radial = SweepDirection(Vector3.forward, Vector3.right, i * (2 * Mathf.PI / 5));
            var axis = Vector3.Cross(Vector3.up, radial);
            var tip = root + radial * opening + Vector3.up * (bloomed ? .55f + (i % 2) * .18f : .36f);
            Petal(root, tip, axis, bloomed ? .24f : .12f, i % 2 == 0 ? HealLight : Mint);
        }
        if (bloomed)
            AddPulseLight(floor + Vector3.up * .5f, HealLight, .62f);
    }

    void DrawVenomArc(BattleAttack attack, Vector3 start, Vector3 end, float progress)
    {
        Vector3 point =
            MovingAttackPoint(attack, start + Vector3.up * attack.Height, progress, useOrigin: true) +
            Vector3.up * .51f;
        DrawOrb(point, Vector3.up, .23f, Venom, null);
        Vector3 backward = (start - end).normalized;
        for (int i = 1; i <= 3; i++)
        {
            Vector3 trail = point + backward * (i * .23f) + Vector3.up * (i * .05f);
            GlowDisc(trail, lens.transform.right * .14f, lens.transform.up * .14f,
                     Opacity(Venom, (.64f - .14f * i)));
        }
    }

    void DrawMagneticPull(Vector3 center, float radius, float clock)
    {
        for (int i = 0; i < 6; i++)
        {
            Vector3 radial = SweepDirection(Vector3.forward, Vector3.right, i * (Mathf.PI / 3));
            Vector3 side = Vector3.Cross(Vector3.up, radial);
            float reach = radius * (1 - .84f * Mathf.Repeat(clock * 2.7f + (i % 2) * .12f, 1));
            Vector3 tip = center + radial * reach + Vector3.up * .34f;
            Vector3 tail = tip + radial * .46f;
            EffectTip(tip, tail + side * .24f, tail - side * .24f, Opacity(Ivory, .91f),
                      Opacity(Lightning, .52f));
        }
    }

    void DrawEnemyStrike(BattleAttack attack, Vector3 start, Vector3 end, Vector3 forward, Vector3 side,
                         float clock, float tick, float progress)
    {
        int model = attack.ModelIndex;
        Color tint = EnemyLights[model - 1];
        float radius = attack.Radius;
        Vector3 up = Vector3.up;
        Vector3 center = end + up * attack.Height;
        if (model is 6 or 7 or 8 or 10 or 15 or 16 or 21 or 22 or 24 or 25 or 29)
            center = MovingAttackPoint(attack, center, progress);
        Vector3 suspended = center + up * ProjectileHeight;
        Vector3 source;
        Color hot = Opacity(Color.Lerp(tint, Ivory, .68f), .92f);

        switch (model)
        {
        case 1:
            Bolt(start + up * .04f, end + up * .04f, side, .076f, tint, start.x * 3 + start.z * 2);
            for (int i = 0; i < 5; i++)
            {
                Vector3 root = Vector3.Lerp(start, end, i * .25f);
                Vector3 offset = side * ((i % 2 == 0 ? 1 : -1) * radius);
                Petal(root, root + offset * (.73f + .3f * tick) + up * (.3f + i % 3 * .14f), side, .13f,
                      tint);
            }
            break;
        case 2:
            for (int i = -1; i <= 1; i++)
            {
                Vector3 claw = end + side * (i * .23f) + up * (.51f + frame.EnemyHeight + i * .13f);
                Vector3 sweep = start + side * (i * .39f) + up * (.19f + frame.EnemyHeight);
                Streak(claw, sweep, .095f, .017f, hot, Opacity(tint, 0), true);
            }
            break;
        case 3:
            source = actors[enemySide].AbilityOrigin;
            GlowDisc(source, lens.transform.right * .21f, lens.transform.up * .18f, Opacity(Amber, .88f));
            for (int i = -2; i <= 2; i++)
            {
                Vector3 tip = end + side * (radius * i * .45f) + up * (.46f + .23f * Mathf.Sin(tick * 7 + i));
                Vector3 mid = Vector3.Lerp(source, tip, .5f) + up * (.21f + .19f * (i & 1));
                Streak(source, mid, .14f, .32f, hot, Opacity(tint, .85f), true);
                Streak(mid, tip, .32f, .12f, Opacity(tint, .85f), Opacity(tint, .27f), true);
                GlowDisc(tip, lens.transform.right * .38f, lens.transform.up * .43f, Opacity(Fire, .58f));
            }
            // 高温の中心から舞い上がる火の粉。リプレイでもその時刻の位置を再現する。
            for (int i = 0; i < 19; i++)
            {
                float flight = Mathf.Repeat(tick * .69f + i * .618f, 1);
                float spread = Mathf.Sin(i * 7.14f);
                Vector3 path = end + side * (radius * spread) + up * (.52f + .12f * (i % 5));
                Vector3 ember = Vector3.Lerp(source, path, flight) + up * (.48f * flight * flight);
                Streak(ember, ember - forward * (.05f + .09f * flight) - up * (.07f * flight), .024f, .006f,
                       Opacity(Amber, .92f), Opacity(tint, .16f), true);
            }
            break;
        case 4:
            DrawSeed(end, clock, true);
            break;
        case 5:
            source = actors[enemySide].AbilityOrigin;
            Vector3 beamEnd =
                frame.PlayerHit ? ImpactSurface(1 - enemySide, out _) : end + up * ProjectileHeight;
            Lance(source, beamEnd, .24f + .053f * Mathf.Sin(clock * 38), tint);
            DrawOrb(source, forward, .27f, tint, null);
            break;
        case 6:
            Vector3 stingerTip = suspended + forward * .20f;
            Vector3 rootNeedle = suspended - forward * .46f;
            Streak(rootNeedle, rootNeedle - forward * .38f, .063f, .005f, hot, Opacity(Amber, 0), true);
            Petal(rootNeedle, stingerTip, up, .104f, tint);
            Petal(rootNeedle, stingerTip, side, .104f, tint);
            Lance(rootNeedle, stingerTip, .083f, Amber);
            GlowDisc(stingerTip, lens.transform.right * .13f, lens.transform.up * .13f, hot);
            break;
        case 7:
            GroundBand(new Vector3(center.x, AttackFloor, center.z), radius * .68f, radius,
                       Opacity(Ice, .58f));
            for (int i = -2; i <= 2; i++)
            {
                int distance = Mathf.Abs(i);
                Vector3 root = center + side * (i * .37f) + forward * (-.34f + distance * .16f);
                Vector3 tip = root + up * (1.07f - distance * .19f) + forward * .70f + side * (i * .09f);
                DrawCrystal(Vector3.Lerp(root, tip, .56f), (tip - root).normalized, .38f - distance * .045f,
                            .94f);
            }
            break;
        case 8:
            Vector3 featherSide = side * .83f + up * .56f;
            Petal(suspended - forward * .73f, suspended + forward * .21f, featherSide, .21f, tint);
            for (int i = 0; i < 3; i++)
            {
                Vector3 barb = suspended - forward * (i * .14f);
                Streak(barb - forward * .21f + featherSide * .14f, barb, .024f, .012f, hot, hot);
            }
            break;
        case 9:
            for (int i = -2; i <= 2; i++)
            {
                float snap = Mathf.Sin(tick * Mathf.PI);
                Vector3 bite = Vector3.Lerp(start, end, .82f) + side * (i * .28f);
                Vector3 upper = bite + up * (1.65f - .23f * snap - .055f * i * i);
                Vector3 lower = bite + up * (.47f + .23f * snap + .025f * i * i);
                EffectTip(upper - up * .27f, upper - side * .12f, upper + side * .12f, hot,
                          Opacity(tint, .58f));
                EffectTip(lower + up * .24f, lower - side * .11f, lower + side * .11f, hot,
                          Opacity(tint, .58f));
            }
            break;
        case 10:
            DrawOrb(suspended, forward, .31f, tint, null);
            FieldRing(suspended, side, up, .49f, .11f, clock * 13, 3, hot);
            Streak(suspended, suspended - forward * .69f, .23f, 0, Opacity(tint, .74f), Opacity(tint, 0),
                   true);
            break;
        case 11:
            Vector3 pincer = Vector3.Lerp(start, end, .67f) + up * .96f;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 bend = pincer + side * (i * (.52f - .22f * tick));
                Petal(start + up * .49f, bend, side, .17f, tint);
                Petal(bend, end + up * .79f, up, .19f, tint);
            }
            break;
        case 12:
            ElectricRing(end, attack.InnerRadius, radius, tint, clock);
            break;
        case 13:
            Lance(start + up * .36f, end + up * .36f, .22f, tint);
            GroundLine(start, end, side, radius, Opacity(tint, .37f));
            for (int i = 1; i <= 3; i++)
            {
                Vector3 pillar = Vector3.Lerp(start, end, i * .25f);
                Petal(pillar, pillar + up * (.44f + .27f * (i % 2)), side, .13f, tint);
            }
            break;
        case 14:
            GroundBand(end, radius * .65f, radius, Opacity(Venom, .77f));
            AttackBurst(end, tint, tick, 7, .87f, .9f);
            break;
        case 15:
            float spore = radius > .3f ? .34f : .23f;
            DrawOrb(suspended, forward, spore, tint, null);
            for (int i = 0; i < (radius > .3f ? 5 : 2); i++)
            {
                float angle = clock * 5.3f + i * 2.39996f;
                Vector3 speck =
                    suspended + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * (spore * 1.39f);
                GlowDisc(speck, lens.transform.right * .092f, lens.transform.up * .092f, Opacity(tint, .79f));
            }
            break;
        case 16:
            Vector3 poison = center + up * .38f;
            Streak(poison, start + up * .13f, .22f, .11f, hot, Opacity(tint, .62f), true);
            DrawOrb(poison, forward, .21f, tint, null);
            GlowDisc(poison - forward * .49f, lens.transform.right * .29f, lens.transform.up * .22f,
                     Opacity(tint, .37f));
            break;
        case 17:
            FieldRing(end + up * .29f, Vector3.right, Vector3.forward, radius, .39f, clock * 19, 3, hot);
            FieldRing(end + up * .48f, Vector3.right, Vector3.forward, radius * .77f, .20f, clock * 19, 3,
                      Opacity(tint, .74f));
            AttackBurst(end, StoneDust, tick, 5, 1.12f, .31f);
            break;
        case 18:
            source = actors[enemySide].AbilityOrigin;
            for (int i = 0; i < 3; i++)
            {
                float reach = .34f + i * .26f + tick * .075f;
                Vector3 pulse = Vector3.Lerp(source, end + up * .74f, reach);
                FieldRing(pulse, side, up * .53f, radius * reach, .13f + .055f * i, 0, 2,
                          Opacity(tint, .61f + i * .11f));
            }
            break;
        case 19:
            InkPool(end, radius, clock);
            break;
        case 20:
            FieldRing(end + up * .13f, side, forward, radius * 1.35f, .31f, clock * 7, 3, hot);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 splash = end + side * (i * .53f);
                Petal(start + side * (i * .25f), splash + up * (i == 0 ? 1.34f : .61f), side, .26f, tint);
            }
            break;
        case 21:
            Vector3 flame = center + up * 1.02f;
            DrawOrb(flame, up, .28f, tint, BattleElement.Fire);
            FieldRing(center, Vector3.right, Vector3.forward, radius, .12f, clock * 7, 3, hot);
            Streak(flame, flame + up * .51f, .19f, .045f, hot, Opacity(tint, 0), true);
            AddPulseLight(flame, tint, .55f);
            break;
        case 22:
            Vector3 drill = center + up * .84f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 hub = drill - forward * (i * .20f);
                FieldRing(hub, side, up, .16f + i * .13f, .075f, clock * 28 - i, 3, hot);
            }
            Lance(drill + forward * .34f, drill - forward * .84f, .16f, tint);
            break;
        case 23:
            ElectricRing(end, radius * .81f, radius, tint, clock);
            DrawMagneticPull(end, radius, clock * .52f);
            break;
        case 24:
            Vector3 top = center + up * .41f;
            Vector3 spinAxis = (up + forward * .25f + side * (.12f * Mathf.Sin(clock * 11))).normalized;
            Vector3 across = Vector3.Cross(spinAxis, forward).normalized;
            Vector3 along = Vector3.Cross(across, spinAxis);
            Vector3 topView = (lens.transform.position - top).normalized;
            float viewAlongAxis = Vector3.Dot(spinAxis, topView);
            float turn = clock * 26;
            float cosTurn = Mathf.Cos(turn);
            float sinTurn = Mathf.Sin(turn);
            Vector3 spinAcross = across * cosTurn + along * sinTurn;
            Vector3 spinAlong = along * cosTurn - across * sinTurn;
            var enamel = new Color(.12f, .24f, .49f);
            var steel = new Color(.08f, .15f, .22f);
            var gold = new Color(.83f, .59f, .22f);
            Vector3 rim = top + spinAxis * .046f;
            Vector3 baseRim = top - spinAxis * .062f;
            Vector3 neck = top + spinAxis * .205f;
            Vector3 foot = top - spinAxis * .29f;
            Vector3 crown = top + spinAxis * .32f;
            // 発光メッシュは深度を書かないので、見えている面だけを描く。
            for (int i = 0; i < ShellSides; i++)
            {
                Vector3 a = ShellRing[i];
                Vector3 b = ShellRing[(i + 1) % ShellSides];
                Vector3 from = spinAcross * a.x + spinAlong * a.y;
                Vector3 to = spinAcross * b.x + spinAlong * b.y;
                Vector3 radial = (from + to).normalized;
                float face = Vector3.Dot(radial, topView);
                float light = Mathf.Clamp01(.36f + radial.y * .39f - radial.x * .26f);
                bool inlay = i % 4 == 0;
                Color shoulder = Opacity(Color.Lerp(enamel, Sky, light * .43f), .93f);
                Color belt = Opacity(Color.Lerp(inlay ? tint : gold, Ivory, light * .34f), .94f);
                Color underbody = Opacity(Color.Lerp(steel, enamel, .36f + light * .45f), .91f);
                if (face > 0)
                    EffectQuad(rim + from * .43f, rim + to * .43f, baseRim + to * .42f, baseRim + from * .42f,
                               belt, underbody);
                if (face * .16f + viewAlongAxis * .29f > 0)
                    EffectQuad(neck + from * .14f, neck + to * .14f, rim + to * .43f, rim + from * .43f,
                               shoulder, inlay ? Opacity(Color.Lerp(tint, enamel, .30f), .93f) : shoulder);
                if (face * .23f - viewAlongAxis * .42f > 0)
                    EffectTip(foot, baseRim + from * .42f, baseRim + to * .42f, belt, underbody);
                Color shaft = Opacity(Color.Lerp(steel, Sky, light * .40f), .96f);
                if (face * .115f + viewAlongAxis * .045f > 0)
                    EffectQuad(crown + from * .095f, crown + to * .095f, neck + to * .14f, neck + from * .14f,
                               shaft, underbody);
                if (viewAlongAxis > 0)
                    EffectTip(crown, crown + from * .095f, crown + to * .095f, shaft, shaft);
            }
            GroundBand(new Vector3(center.x, AttackFloor, center.z), .29f, radius, Opacity(tint, .54f));
            break;
        case 25:
            Vector3 thorn = center + up * .57f;
            Petal(thorn - forward * .42f, thorn + forward * .32f, side, .125f, tint);
            Petal(thorn - forward * .33f, thorn + forward * .32f, up, .095f, tint);
            break;
        case 26:
            source = actors[enemySide].AbilityOrigin;
            var tipPoint =
                frame.PlayerHit ? ImpactSurface(1 - enemySide, out _) : end + up * ProjectileHeight;
            Lance(source, tipPoint, .17f, tint);
            Petal(source, tipPoint, up, .22f * (1 - tick), tint);
            Vector3 ray = (tipPoint - source).normalized;
            FieldRing(source + ray * .39f, side, Vector3.Cross(ray, side), .20f + tick * .22f, .085f,
                      clock * 8, 3, hot);
            break;
        case 27:
            GroundBand(end, radius * .75f, radius, Opacity(tint, .67f));
            for (int i = 0; i < 6; i++)
            {
                Vector3 radial =
                    SweepDirection(Vector3.forward, Vector3.right, i * (Mathf.PI / 3) + tick * .3f);
                Vector3 ghost = end + radial * (radius * (.40f + tick * .58f)) + up * (.22f + .54f * tick);
                Streak(ghost + up * .43f, ghost - radial * .33f, .11f, .29f, hot, Opacity(tint, 0), true);
            }
            break;
        case 28:
            GroundBand(end, radius * tick, radius, Opacity(tint, .61f * (1 - tick * .54f)));
            AttackBurst(end, tint, tick, 9, 1.62f, .88f);
            break;
        case 29:
            DrawVortex(center, radius, clock, tint);
            break;
        case 30:
            source = actors[enemySide].AbilityOrigin;
            Vector3 needle = frame.PlayerHit ? ImpactSurface(1 - enemySide, out _) : end + up * .89f;
            Vector3 taper = Vector3.Lerp(source, needle, .66f);
            float thickness = radius * .42f;
            Lance(source, needle, thickness, tint, .72f);
            Petal(taper, needle, up, thickness, tint);
            Petal(taper, needle, side, thickness, tint);
            DrawOrb(source, forward, .175f, Amber, null);
            FieldRing(source, side, up, .30f + tick * .16f, .064f, clock * .76f, 12, hot);
            FieldRing(start + up * .02f, Vector3.right, Vector3.forward, .81f, .09f, clock * .76f, 6, hot);
            break;
        }
    }

    void DrawSharkWake(Vector3 start, Vector3 end, Vector3 forward, Vector3 side, float tick)
    {
        float releaseAge = Mathf.Max(0, frameStarted - enemyRelease);
        float progress = Mathf.Clamp01(releaseAge / .2f + tick * .5f);
        Vector3 apex = Vector3.Lerp(start, end, progress * .62f) + Vector3.up * .08f;
        Color foam = Opacity(Sky, .85f);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector3 wake = apex - forward * (.5f + progress * .33f) + side * (.65f * i);
            Streak(apex, wake, .12f, .07f, foam, Opacity(Ice, 0), true);
        }
    }

    void ElectricRing(Vector3 center, float inner, float outer, Color tint, float clock)
    {
        GroundBand(center, inner, outer, Opacity(tint, .31f));
        Vector3 lift = Vector3.up * .10f;
        FieldRing(center + lift, Vector3.right, Vector3.forward, outer, .18f, clock * 6, 6,
                  Opacity(tint, .92f));
        for (int i = 0; i < 6; i++)
        {
            float angle = clock * 5 + i * Mathf.PI / 3;
            Vector3 radial = SweepDirection(Vector3.right, Vector3.forward, angle);
            Vector3 near = center + radial * Mathf.Lerp(inner, outer, .35f);
            Vector3 far = center + radial * outer + Vector3.up * (.19f + .19f * (i % 2));
            Bolt(near, far, Vector3.up, .026f, tint, clock * 180 + i);
        }
    }

    void AttackBurst(Vector3 center, Color tint, float age, int count, float reach, float height)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2.39996f;
            Vector3 radial = SweepDirection(Vector3.forward, Vector3.right, angle);
            float travel = (.30f + .70f * age) * reach * (.63f + (i % 3) * .17f);
            Vector3 tip =
                center + radial * travel + Vector3.up * (height * (.38f + .62f * Mathf.Sin(age * Mathf.PI)));
            Vector3 tail = center + radial * (travel * .54f);
            Color core = Opacity(Color.Lerp(tint, Ivory, .59f), 1 - age * .62f);
            Streak(tip, tail, .085f, .015f, core, Opacity(tint, 0), true);
        }
    }

    void InkPool(Vector3 center, float radius, float clock)
    {
        GroundBand(center, 0, radius, Opacity(Ink, .94f));
        FieldRing(center + Vector3.up * .013f, Vector3.right, Vector3.forward, radius, .15f, clock * .82f, 4,
                  Opacity(Lightning, .75f));
        for (int i = 0; i < 6; i++)
        {
            float cycle = Mathf.Repeat(clock * 1.7f + i * .381966f, 1);
            Vector3 radial = SweepDirection(Vector3.forward, Vector3.right, i * 2.39996f);
            Vector3 bubble =
                center + radial * (radius * (.4f + (i % 3) * .14f)) + Vector3.up * (.11f + cycle * .49f);
            float size = .16f + cycle * .17f;
            GlowDisc(bubble, lens.transform.right * size, lens.transform.up * size,
                     Opacity(Color.Lerp(Ink, Rose, .34f), Mathf.Sin(cycle * Mathf.PI) * .77f));
        }
    }

    void DrawVortex(Vector3 center, float radius, float clock, Color tint)
    {
        GroundBand(center, radius * .78f, radius, Opacity(Ice, .52f));
        for (int arm = 0; arm < 2; arm++)
        {
            float angle = clock * 14 + arm * Mathf.PI;
            Vector3 previous = center + SweepDirection(Vector3.right, Vector3.forward, angle) * .14f;
            for (int i = 1; i <= 14; i++)
            {
                float along = i / 14f;
                Vector3 radial = SweepDirection(Vector3.right, Vector3.forward, angle + along * 9.8f);
                Vector3 next =
                    center + radial * (.14f + along * radius * .88f) + Vector3.up * (along * 2.26f);
                Streak(previous, next, .070f + along * .083f, .10f + along * .053f,
                       Opacity(tint, .75f * (1 - .49f * along)),
                       Opacity(Color.Lerp(tint, Ivory, .58f), .81f * (1 - .41f * along)), true);
                previous = next;
            }
        }
    }

    static int EnemyImpact(BattleFrame current, Vector3 center, ref Vector3 direction, ref Color tint)
    {
        var attacks = current.EnemyAttacks;
        if (attacks == null)
            return 0;

        int model = 0;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < attacks.Count; i++)
        {
            BattleAttack attack = attacks[i];
            if (attack.Phase != BattleAttackPhase.Active)
                continue;
            Vector3 from = new Vector3(attack.FromX, center.y, attack.FromZ);
            Vector3 end = new Vector3(attack.X, center.y, attack.Z);
            Vector3 axis = end - from;
            float length = axis.magnitude;
            float along =
                length < .001f ? 1 : Mathf.Clamp01(Vector3.Dot(center - from, axis) / (length * length));
            Vector3 nearestPoint =
                attack.Shape == BattleAttackShape.Line || attack.Shape == BattleAttackShape.Cone
                    ? Vector3.Lerp(from, end, along)
                    : end;
            Vector3 offset = nearestPoint - center;
            float distance = offset.magnitude;
            float reach = attack.Shape == BattleAttackShape.Cone ? attack.Radius * along : attack.Radius;
            float edge = Mathf.Max(distance - reach, attack.InnerRadius - distance);
            if (edge > .6f || edge >= nearest)
                continue;
            nearest = edge;
            model = attack.ModelIndex;
            if (distance > .06f)
                direction = offset / distance;
            else if (length > .001f)
                direction = -axis / length;
            tint = EnemyLights[model - 1];
        }
        return model;
    }

    void DrawEnemyImpact(int model, Vector3 point, Vector3 direction, Color tint, float age, bool guarded)
    {
        float progress = age / ImpactDuration;
        float fade = 1 - progress;
        var ground = new Vector3(point.x, AttackFloor, point.z);
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        Color edge = Opacity(Color.Lerp(tint, Ivory, .44f), fade * .79f);
        if (guarded)
        {
            FieldRing(point + direction * .037f, side, Vector3.up, .15f + progress * .64f, .07f * fade,
                      progress * 2.7f, 3, edge);
            return;
        }

        switch (model)
        {
        case 1:
        case 4:
        case 7:
        case 14:
        case 17:
        case 19:
        case 20:
        case 27:
        case 28:
            AttackBurst(ground, tint, progress, 6, .68f, .41f * fade);
            break;
        case 5:
        case 12:
        case 13:
        case 23:
            Bolt(point - side * (progress * .8f), point + side * (progress * .8f), Vector3.up, .045f * fade,
                 Opacity(tint, fade), age * 230);
            break;
        default:
            for (int i = -1; i <= 1; i++)
            {
                Vector3 tip = point + side * ((i + .3f) * progress * .66f) +
                              Vector3.up * (.16f + progress * .66f) - direction * (progress * .41f);
                Streak(tip, point, .036f * fade, .013f * fade, edge, Opacity(tint, 0), true);
            }
            break;
        }
    }
}
}
