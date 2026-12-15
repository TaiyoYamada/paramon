using Paramon.Battle;
using UnityEngine;

namespace Paramon
{
public sealed partial class Stage
{
    public static string PreviewReadout => instance.previewReadout;
    public static int PreviewIndex => instance.drawnPreview;
    public static float PreviewValue => instance.previewValue;
    public static float PreviewLimit => instance.previewLimit;
    public static Vector3 PreviewStart => instance.previewStart;
    public static Vector3 PreviewEnd => instance.previewEnd;
    // 押し直した直後は、ひとつ前の実演で描いた発射数を使わない。
    public static int PreviewFirstCycleShots =>
        instance.drawnPreviewStarted == instance.started ? instance.previewFirstCycleShots : 0;

    string previewReadout = "";
    int drawnPreview = -1;
    float previewValue;
    float previewLimit;
    Vector3 previewStart;
    Vector3 previewEnd;
    float drawnPreviewStarted;
    int previewFirstCycleShots;

    void Demonstrate(float age)
    {
        const float enemyX = 1.1f;
        const float padAngle = 138;
        float x = -1.1f;
        float z = 0;
        float enemyZ = 0;
        string pose = "idle";
        string readout = "";
        float distance = 12.6f;
        float viewMidpoint = 0;
        float value = 0;
        float limit = setting;
        previewFirstCycleShots = -1;
        lastImpact[1] = -10;
        var dodgeStart = new Vector3(x, 0, z);
        float Evade(float elapsed)
        {
            float duration = BattleSimulation.DodgeTicks(demonstration.DodgeDistance) * .1f;
            float shift = demonstration.DodgeDistance * Mathf.SmoothStep(0, 1, elapsed / duration);
            // 斜めから見ることで、相手を向いたまま真横へ動いた距離を見せる。
            var side = new Vector2(-enemyZ, enemyX - x).normalized *shift;
            x += side.x;
            z += side.y;
            pose = elapsed >= 0 && elapsed < duration ? "dodge" : "idle";
            return shift;
        }

        switch (preview)
        {
        case 0:
            const float initialDistance = 3.2f;
            float gap =
                Mathf.Lerp(initialDistance, setting, Mathf.SmoothStep(0, 1, (age % 3.4f - .25f) / .8f));
            value = gap;
            x = enemyX - gap;
            distance = 13.4f;
            viewMidpoint = -1.22f;
            bool moving = Mathf.Abs(gap - setting) > .05f && age % 3.4f > .25f;
            pose = moving ? (setting < initialDistance ? "approach" : "retreat") : "idle";
            readout = Mathf.Abs(gap - setting) <= .05f
                          ? L.F("stagepreview.stop_m_from_the_opponent", setting)
                          : L.F("stagepreview.distance_m_target_m", gap, setting);
            break;
        case 1:
        case 2:
            int count = preview == 1 ? 1 : (int)setting;
            float delay = demonstration.ChargeTime;
            float total = delay + 1.3f;
            for (int shot = 0; shot < count - 1; shot++)
                total += BattleSimulation.ChainDelay(shot) * .1f;
            float time = age % total;
            int fired = 0;
            int energy = BattleSimulation.MaxAmmo;
            float latest = delay;
            if (time < delay)
                pose = "charge";
            else
            {
                float next = delay;
                while (fired < count && time >= next)
                {
                    latest = next;
                    next += BattleSimulation.ChainDelay(fired) * .1f;
                    energy -= BattleSimulation.ChainCost(fired);
                    fired++;
                }
                const float muzzle = .48f;
                // 的は手前に向けて斜めに置く。中心の少し前で弾を止め、火花を裏側に隠さない。
                var normal = Quaternion.Euler(0, 90 + padAngle, 0) * Vector3.forward;
                var pad = new Vector3(enemyX, 1, 0) + normal * .39f;
                var origin = new Vector3(x + muzzle, 1, -.10f);
                float travel = Vector3.Distance(origin, pad) * .1f / BattleSimulation.BoltStep(delay);
                float flight = (time - latest) / travel;
                if (time - latest < .35f)
                    pose = "attack";
                if (flight < 1)
                {
                    Glow(Vector3.Lerp(origin, pad, flight), Vector3.one * (.23f + delay * .16f), elements[0],
                         Quaternion.identity);
                }
                else
                {
                    // 毎回の実演の時刻から着弾を求める。途中で値を切り替えても前の光は残さない。
                    lastImpact[1] = ActionTime - (time - latest - travel);
                    impactPoints[1] = pad;
                    impactDirections[1] = normal;
                    impactColors[1] = ElementColors[elements[0]];
                    impactModels[1] = 0;
                    guardedImpacts[1] = false;
                }
            }
            if (age < total)
                previewFirstCycleShots = fired;
            value = preview == 1 ? Mathf.Min(time, delay) : fired;
            limit = preview == 1 ? delay : count;
            if (preview == 1)
                readout = fired == 0 ? L.F("stagepreview.charging_s", time, delay)
                                     : L.F("stagepreview.fire_after_charging_for_s", delay);
            else
                readout = fired == 0 ? L.F("stagepreview.charging_s", time, delay)
                                     : L.F("stagepreview.shots_energy", fired, count, energy);
            break;
        case 3:
        case 4:
            const float sampleLength = 1.65f;
            int example = Mathf.FloorToInt(age / sampleLength) % 3;
            float step = age % sampleLength;
            float damage = example == 0   ? setting - 1
                           : example == 1 ? setting
                                          : Mathf.Max(setting, demonstration.GuardThreshold) + 1;
            value = damage;
            limit = preview == 3 ? Mathf.Max(demonstration.InterruptThreshold, demonstration.GuardThreshold)
                                 : demonstration.GuardThreshold;
            BattleAction current = preview == 3 ? BattleAction.Charge : BattleAction.Wait;
            var reaction =
                BattleSimulation.Defense(demonstration, current, damage, 0, BattleSimulation.MaxAmmo, 0, 0);
            float elapsed = step - .68f;
            pose = preview == 3 ? "charge" : "idle";
            string response = L.T("stagepreview.incoming_shot");
            if (reaction == BattleAction.Dodge)
            {
                enemyZ = 2.4f;
                viewMidpoint = -.84f;
            }
            if (step < .88f)
                Glow(new Vector3(Mathf.Lerp(enemyX - .35f, x + .30f, step / .88f), 1,
                                 Mathf.Lerp(enemyZ, 0, step / .88f)),
                     Vector3.one * (.16f + damage * .013f), 1, Quaternion.identity);
            if (elapsed >= 0)
            {
                if (reaction == BattleAction.Dodge)
                {
                    Evade(elapsed);
                    response =
                        preview == 3 ? L.T("stagepreview.stop_charging_and_dodge") : L.T("combat.dodge");
                }
                else if (reaction == BattleAction.Guard)
                {
                    pose = elapsed < demonstration.GuardDuration ? "guard" : "idle";
                    response = preview == 3 ? L.T("stagepreview.stop_charging_and_guard")
                                            : L.T("stagepreview.guard");
                }
                else
                    response =
                        preview == 3 ? L.T("stagepreview.keep_charging") : L.T("stagepreview.no_guard");
                if (preview == 3 && damage >= demonstration.InterruptThreshold &&
                    damage < demonstration.GuardThreshold)
                    response = L.T("stagepreview.too_little_damage_to_guard");
            }
            readout = L.F("stagepreview.est_damage", damage, response);
            break;
        case 5:
            float dodgeTime = age % 3.4f;
            enemyZ = 2.4f;
            float moved = Evade(dodgeTime - .68f);
            value = moved;
            distance = 12.5f;
            viewMidpoint = -.84f;
            readout = L.F("stagepreview.dodging_m", moved, setting);
            break;
        case 6:
            float guardTime = age % (setting + 1.65f) - .55f;
            value = Mathf.Clamp(guardTime, 0, setting);
            if (guardTime < .15f)
                Glow(new Vector3(Mathf.Lerp(enemyX - .35f, x + .25f, (guardTime + .55f) / .70f), 1, 0),
                     Vector3.one * .32f, 1, Quaternion.identity);
            if (guardTime >= 0 && guardTime < setting)
                pose = "guard";
            readout = guardTime < 0         ? L.F("stagepreview.incoming_shot_guard_for_s", setting)
                      : guardTime < setting ? L.F("stagepreview.guarding_s", guardTime, setting)
                                            : L.F("stagepreview.guard_ends_after_s", setting);
            break;
        case 7:
        case 8:
            float threshold = demonstration.HealStart;
            float duration = demonstration.HealDuration;
            float trigger = preview == 7 ? (BattleSimulation.MaxHp - threshold) / 36f : .65f;
            float healTime = age % (trigger + duration + 1.4f) - trigger;
            float healed = Mathf.Min(BattleSimulation.MaxHp - threshold, BattleSimulation.Healing(duration));
            limit = threshold;
            if (healTime < 0)
            {
                int hp = preview == 7 ? Mathf.CeilToInt(threshold - healTime * 36) : (int)threshold;
                value = hp;
                readout = L.F("stagepreview.hp_heal_at_or_less", hp, threshold);
            }
            else if (healTime < duration)
            {
                pose = "heal";
                value = threshold;
                readout = L.F("stagepreview.hp_healing_s", threshold, healTime, duration);
            }
            else
            {
                value = threshold + healed;
                readout = L.F("stagepreview.hp_heal_complete", threshold, threshold + healed);
            }
            break;
        case 9:
            float refillTime = age % (setting + 2.1f) - .7f;
            int filled = Mathf.Min(BattleSimulation.MaxAmmo, 2 + BattleSimulation.Refill(setting));
            value = refillTime < 0 ? 3 : refillTime < setting ? 2 : filled;
            limit = filled;
            if (refillTime < 0)
                readout = L.T("stagepreview.energy_refill_at_or_less");
            else if (refillTime < setting)
            {
                pose = "refill";
                readout = L.F("stagepreview.energy_refilling_s", refillTime, setting);
            }
            else
                readout = L.F("stagepreview.energy_refill_complete", filled);
            break;
        }
        previewReadout = readout;
        SetPose(0, pose);
        var player = new Vector3(x, 0, z);
        var enemy = new Vector3(enemyX, 0, enemyZ);
        float bearing = Mathf.Atan2(enemy.x - player.x, enemy.z - player.z) * Mathf.Rad2Deg;
        actors[0].transform.SetPositionAndRotation(player, Quaternion.Euler(0, bearing + 17, 0));
        actors[1].transform.SetPositionAndRotation(enemy, Quaternion.Euler(0, bearing + padAngle, 0));
        // 4:3でも実演の上下が説明と定規に重ならないよう、表示枠に合わせて引く。
        float center = viewMidpoint - .158f * distance;
        float depth = distance * ViewHeight / 850;
        Aim(new Vector3(center, 1.65f, -depth), new Vector3(center, .74f - distance * .084f, 0), 37);

        previewValue = value;
        previewLimit = limit;
        previewStart = Vector3.zero;
        previewEnd = Vector3.zero;
        if (preview == 0)
        {
            previewStart = lens.WorldToScreenPoint(player);
            previewEnd = lens.WorldToScreenPoint(enemy);
        }
        else if (preview == 5)
        {
            previewStart = lens.WorldToScreenPoint(dodgeStart);
            previewEnd = lens.WorldToScreenPoint(player);
        }
        drawnPreview = preview;
        drawnPreviewStarted = started;
    }
}
}
