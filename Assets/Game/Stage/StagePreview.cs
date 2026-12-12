using Paramon.Battle;
using UnityEngine;

namespace Paramon
{
public sealed partial class Stage
{
    public static string PreviewReadout => instance.previewReadout;
    string previewReadout = "";

    void Demonstrate(float age)
    {
        const float enemyX = 1.1f;
        float x = -1.1f;
        float z = 0;
        float enemyZ = 0;
        string pose = "idle";
        string readout = "";
        float distance = 12.6f;
        float viewMidpoint = 0;
        float Evade(float elapsed)
        {
            float duration = BattleSimulation.DodgeTicks(demonstration.DodgeDistance) * .1f;
            float shift = demonstration.DodgeDistance * Mathf.SmoothStep(0, 1, elapsed / duration);
            // 斜めから見ることで、相手を向いたまま真横へ動いた距離を見せる。
            var side = new Vector2(-enemyZ, enemyX - x).normalized * shift;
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
            x = enemyX - gap;
            distance = 13.4f;
            viewMidpoint = -1.22f;
            bool moving = Mathf.Abs(gap - setting) > .05f && age % 3.4f > .25f;
            pose = moving ? (setting < initialDistance ? "approach" : "retreat") : "idle";
            readout = Mathf.Abs(gap - setting) <= .05f
                ? $"［相手{{あいて}}］と {setting:0.0} m はなれて とまる"
                : $"［距離{{きょり}}］ {gap:0.0} m  →  ［目安{{めやす}}］ {setting:0.0} m";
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
                float flight = (time - latest) * BattleSimulation.BoltStep(delay) / ((enemyX - x - muzzle) * .1f);
                if (time - latest < .35f)
                    pose = "attack";
                if (flight < 1)
                {
                    Glow(new Vector3(Mathf.Lerp(x + muzzle, enemyX, flight), 1, 0),
                         Vector3.one * (.23f + delay * .16f), elements[0], Quaternion.identity);
                }
            }
            if (preview == 1)
                readout = fired == 0 ? $"ためている  {time:0.0} / {delay:0.0}［秒{{びょう}}］"
                                     : $"{delay:0.0}［秒{{びょう}}］ためて［発射{{はっしゃ}}］";
            else
                readout = fired == 0 ? $"ためている  {time:0.0} / {delay:0.0}［秒{{びょう}}］"
                                     : $"{fired} / {count}［回{{かい}}］ ［発射{{はっしゃ}}］　エネルギー {energy}";
            break;
        case 3:
        case 4:
            const float sampleLength = 1.65f;
            int example = Mathf.FloorToInt(age / sampleLength) % 3;
            float step = age % sampleLength;
            float damage = example == 0   ? setting - 1
                           : example == 1 ? setting
                                          : Mathf.Max(setting, demonstration.GuardThreshold) + 1;
            BattleAction current = preview == 3 ? BattleAction.Charge : BattleAction.Wait;
            var reaction = BattleSimulation.Defense(demonstration, current, damage, 0, BattleSimulation.MaxAmmo, 0, 0);
            float elapsed = step - .68f;
            pose = preview == 3 ? "charge" : "idle";
            string response = "［弾{たま}］が［来{く}］る";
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
                    response = preview == 3 ? "ためるのをやめてよける" : "よける";
                }
                else if (reaction == BattleAction.Guard)
                {
                    pose = elapsed < demonstration.GuardDuration ? "guard" : "idle";
                    response = preview == 3 ? "ためるのをやめてガード" : "ガードする";
                }
                else
                    response = preview == 3 ? "ため［続{つづ}］ける" : "ガードしない";
                if (preview == 3 && damage >= demonstration.InterruptThreshold && damage < demonstration.GuardThreshold)
                    response = "ガードの［目安{めやす}］にとどかない";
            }
            readout = $"［予想{{よそう}}］ダメージ {damage:0}  →  {response}";
            break;
        case 5:
            float dodgeTime = age % 3.4f;
            enemyZ = 2.4f;
            float moved = Evade(dodgeTime - .68f);
            distance = 12.5f;
            viewMidpoint = -.84f;
            if (dodgeTime < 1.12f)
            {
                Vector3 start = new Vector3(enemyX - .26f, 1, enemyZ - .28f);
                Vector3 end = new Vector3(-1.1f, 1, 0);
                Glow(Vector3.Lerp(start, end, dodgeTime / 1.12f), Vector3.one * .35f, 1, Quaternion.identity);
            }
            readout = $"［横{{よこ}}］に {moved:0.0} / {setting:0.0} m よける";
            break;
        case 6:
            float guardTime = age % (setting + 1.65f) - .55f;
            if (guardTime < .15f)
                Glow(new Vector3(Mathf.Lerp(enemyX - .35f, x + .25f, (guardTime + .55f) / .70f), 1, 0),
                     Vector3.one * .32f, 1, Quaternion.identity);
            if (guardTime >= 0 && guardTime < setting)
                pose = "guard";
            readout =
                guardTime < 0 ? $"［弾{{たま}}］が［来{{く}}］る  →  {setting:0.0}［秒{{びょう}}］ガード"
                : guardTime < setting ? $"ガード  {guardTime:0.0} / {setting:0.0}［秒{{びょう}}］"
                                      : $"{setting:0.0}［秒{{びょう}}］でガード［終了{{しゅうりょう}}］";
            break;
        case 7:
        case 8:
            float threshold = demonstration.HealStart;
            float duration = demonstration.HealDuration;
            float trigger = preview == 7 ? (BattleSimulation.MaxHp - threshold) / 36f : .65f;
            float healTime = age % (trigger + duration + 1.4f) - trigger;
            float healed = Mathf.Min(BattleSimulation.MaxHp - threshold, BattleSimulation.Healing(duration));
            if (healTime < 0)
            {
                int hp = preview == 7 ? Mathf.CeilToInt(threshold - healTime * 36) : (int)threshold;
                readout = $"HP {hp}  →  {threshold:0}［以下{{いか}}］で［回復{{かいふく}}］";
            }
            else if (healTime < duration)
            {
                pose = "heal";
                readout =
                    $"HP {threshold:0}  ［回復中{{かいふくちゅう}}］  {healTime:0.0} / {duration:0.0}［秒{{びょう}}］";
            }
            else
                readout = $"HP {threshold:0} → {threshold + healed:0.#}  ［回復完了{{かいふくかんりょう}}］";
            break;
        case 9:
            float refillTime = age % (setting + 2.1f) - .7f;
            int filled = Mathf.Min(BattleSimulation.MaxAmmo, 2 + BattleSimulation.Refill(setting));
            if (refillTime < 0)
                readout = "エネルギー 3  →  2［以下{いか}］でためる";
            else if (refillTime < setting)
            {
                pose = "refill";
                readout =
                    $"エネルギー 2  ［補充中{{ほじゅうちゅう}}］  {refillTime:0.0} / {setting:0.0}［秒{{びょう}}］";
            }
            else
                readout = $"エネルギー 2 → {filled}  ［補充完了{{ほじゅうかんりょう}}］";
            break;
        }
        previewReadout = readout;
        SetPose(0, pose);
        var player = new Vector3(x, 0, z);
        var enemy = new Vector3(enemyX, 0, enemyZ);
        float bearing = Mathf.Atan2(enemy.x - player.x, enemy.z - player.z) * Mathf.Rad2Deg;
        actors[0].transform.SetPositionAndRotation(player, Quaternion.Euler(0, bearing + 17, 0));
        actors[1].transform.SetPositionAndRotation(enemy, Quaternion.Euler(0, bearing + 152, 0));
        float center = viewMidpoint - .158f * distance * lens.aspect / 1.42f;
        Aim(new Vector3(center, 1.65f, -distance), new Vector3(center, 1.01f - distance * .084f, 0), 36);
    }
}
}
