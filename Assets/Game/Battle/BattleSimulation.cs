using System;
using System.Collections.Generic;

namespace Paramon.Battle
{
    public enum BattleAction { Attack, Charge, Guard, Dodge, Heal, Refill, Wait }

    public sealed class EnemyProfile
    {
        public string Name { get; }
        public string Description { get; }
        internal BattleSettings Settings { get; }

        internal EnemyProfile(string name, string description, BattleSettings settings)
        {
            Name = name;
            Description = description;
            Settings = settings;
        }
    }

    public sealed class BattleFrame
    {
        public float Time { get; internal set; }
        public float PlayerHp { get; internal set; }
        public float EnemyHp { get; internal set; }
        public int Ammo { get; internal set; }
        public int EnemyAmmo { get; internal set; }
        public BattleAction PlayerAction { get; internal set; }
        public BattleAction EnemyAction { get; internal set; }
        public string Event { get; internal set; }
        public bool PlayerHit { get; internal set; }
        public bool EnemyHit { get; internal set; }
    }

    public sealed class BattleResult
    {
        public float Duration => Frames[Frames.Count - 1].Time;
        public float PlayerHp => Frames[Frames.Count - 1].PlayerHp;
        public float EnemyHp => Frames[Frames.Count - 1].EnemyHp;
        public float PlayerMaxHp => BattleSimulation.MaxHp;
        public float EnemyMaxHp => BattleSimulation.MaxHp;
        public bool Won => !Draw && PlayerHp > EnemyHp;
        public bool Draw => Math.Abs(PlayerHp - EnemyHp) < 0.001f;
        public IReadOnlyList<BattleFrame> Frames { get; }

        internal BattleResult(List<BattleFrame> frames)
        {
            Frames = frames.AsReadOnly();
        }
    }

    public static class BattleSimulation
    {
        public const int MaxHp = 100;
        public const int MaxAmmo = 12;
        public const int FatigueStart = 150;
        public const int MaxTicks = 900;
        private const int GuardCooldown = 17;
        private const int DodgeCooldown = 25;
        private const int DodgeTicks = 4;
        private const int DodgeCost = 2;

        public static IReadOnlyList<EnemyProfile> Enemies { get; } = Array.AsReadOnly(new[]
        {
            new EnemyProfile("ラッシュ", "短いため時間で、素早く連射する",
                new BattleSettings { ChargeTime = 0.3f, BurstShots = 4, InterruptThreshold = 0.18f,
                    GuardThreshold = 0.32f, DodgeThreshold = 0.67f, GuardDuration = 1.14f,
                    HealStart = 0.58f, HealEnd = 0.88f, RefillStart = 0.05f, RefillEnd = 0.64f }),
            new EnemyProfile("バスター", "長くためて、ガードを貫く攻撃を放つ",
                new BattleSettings { ChargeTime = 0.930784337f, BurstShots = 2, InterruptThreshold = 0.00657394901f,
                    GuardThreshold = 0.407596504f, DodgeThreshold = 0.6184174f, GuardDuration = 0.799594773f,
                    HealStart = 0.704742938f, HealEnd = 0.795888261f, RefillStart = 0.0991598833f, RefillEnd = 0.534285856f }),
            new EnemyProfile("シェル", "攻撃を読んで、長くガードする",
                new BattleSettings { ChargeTime = 0.631775851f, BurstShots = 4, InterruptThreshold = 0.489664876f,
                    GuardThreshold = 0.2640456f, DodgeThreshold = 0.918201178f, GuardDuration = 0.911110652f,
                    HealStart = 0.254763729f, HealEnd = 0.260039169f, RefillStart = 0.247365053f, RefillEnd = 0.648393175f }),
            new EnemyProfile("ステップ", "攻撃の予告に反応して、すばやく回避する",
                new BattleSettings { ChargeTime = 0.40868728f, BurstShots = 2, InterruptThreshold = 0.280798342f,
                    GuardThreshold = 0.665208301f, DodgeThreshold = 0.0684202677f, GuardDuration = 0.784281151f,
                    HealStart = 0.706646933f, HealEnd = 0.822699307f, RefillStart = 0.0268313456f, RefillEnd = 0.407316282f }),
            new EnemyProfile("リペア", "減った体力を、早めに回復する",
                new BattleSettings { ChargeTime = 0.517384024f, BurstShots = 5, InterruptThreshold = 0.608607657f,
                    GuardThreshold = 0.336940974f, DodgeThreshold = 0.257478063f, GuardDuration = 0.433853517f,
                    HealStart = 0.602404785f, HealEnd = 0.993610539f, RefillStart = 0.119703328f, RefillEnd = 0.901935719f })
        });

        public static BattleResult Run(BattleSettings settings, int enemyIndex, int seed = 1)
        {
            return Run(settings, Enemies[enemyIndex].Settings, seed);
        }

        public static BattleResult Run(BattleSettings settings, BattleSettings opponent, int seed = 1)
        {
            var player = new Fighter(settings.Normalized());
            var enemy = new Fighter(opponent.Normalized());
            var frames = new List<BattleFrame>(MaxTicks + 1) { Snapshot(0, player, enemy, 0, 0) };
            uint random = unchecked((uint)seed) ^ 0x9E3779B9u;
            for (int tick = 1; tick <= MaxTicks; tick++)
            {
                float playerThreat = enemy.Threat;
                float enemyThreat = player.Threat;
                // 同じ刻みの揺らぎを共有し、引数の順序で有利な側が変わらないようにする。
                int roll = (int)(Next(ref random) & 255);
                float fatigue = Math.Min(1, Math.Max(0, (tick - FatigueStart) / 120f));
                Shot playerShot = player.Advance(playerThreat, roll, fatigue);
                Shot enemyShot = enemy.Advance(enemyThreat, roll, fatigue);
                float playerDamage = player.Receive(enemyShot);
                float enemyDamage = enemy.Receive(playerShot);
                if (tick > 400)
                {
                    // 長時間攻撃が通らない組み合わせは疲労でも体力を消耗する。
                    player.Hp = Math.Max(0, player.Hp - 0.35f);
                    enemy.Hp = Math.Max(0, enemy.Hp - 0.35f);
                }
                frames.Add(Snapshot(tick, player, enemy, playerDamage, enemyDamage));
                if (player.Hp <= 0 || enemy.Hp <= 0)
                    break;
            }
            return new BattleResult(frames);
        }

        private static BattleFrame Snapshot(int tick, Fighter player, Fighter enemy, float playerDamage, float enemyDamage)
        {
            string message = string.Empty;
            if (playerDamage > 0)
                message = "味方が被弾";
            if (enemyDamage > 0)
                message = playerDamage > 0 ? "両者が被弾" : "相手が被弾";
            return new BattleFrame
            {
                Time = tick / 10f,
                PlayerHp = player.Hp,
                EnemyHp = enemy.Hp,
                Ammo = player.Ammo,
                EnemyAmmo = enemy.Ammo,
                PlayerAction = player.Action,
                EnemyAction = enemy.Action,
                Event = message,
                PlayerHit = playerDamage > 0,
                EnemyHit = enemyDamage > 0
            };
        }

        private static uint Next(ref uint state)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return state >> 8;
        }

        private readonly struct Shot
        {
            public readonly float Damage;
            public readonly bool Piercing;

            public Shot(float damage, bool piercing)
            {
                Damage = damage;
                Piercing = piercing;
            }
        }

        private sealed class Fighter
        {
            private readonly BattleSettings settings;
            private readonly int chargeTicks;
            private int remaining;
            private int shots;
            private int guardCooldown;
            private int dodgeCooldown;
            private int recoveryCharges = 5;
            private bool healing;
            private bool refilling;

            public float Hp = MaxHp;
            public int Ammo = MaxAmmo;
            public BattleAction Action = BattleAction.Wait;

            public float Threat
            {
                get
                {
                    if (Action == BattleAction.Charge && remaining <= 3)
                        return 0.24f + settings.ChargeTime * 0.46f + shots * 0.064f;
                    if (Action == BattleAction.Attack && shots > 0)
                        return 0.2f + settings.ChargeTime * 0.3f + shots * 0.056f;
                    return 0;
                }
            }

            public Fighter(BattleSettings settings)
            {
                this.settings = settings;
                chargeTicks = (int)Math.Round(settings.ChargeTime * 10);
            }

            public Shot Advance(float threat, int roll, float fatigue)
            {
                guardCooldown = Math.Max(0, guardCooldown - 1);
                dodgeCooldown = Math.Max(0, dodgeCooldown - 1);
                if (remaining > 0)
                    remaining--;

                // 構えを終える直前の一撃も、予告を読めば防御できる。
                bool canReact = (Action == BattleAction.Wait && remaining == 0) ||
                    (Action == BattleAction.Charge && threat >= settings.InterruptThreshold);
                if (canReact && threat > 0)
                {
                    if (threat >= settings.DodgeThreshold && dodgeCooldown == 0 && Ammo >= DodgeCost)
                    {
                        Ammo -= DodgeCost;
                        dodgeCooldown = DodgeCooldown;
                        Start(BattleAction.Dodge, DodgeTicks);
                        return default;
                    }
                    if (threat >= settings.GuardThreshold && guardCooldown == 0)
                    {
                        guardCooldown = GuardCooldown;
                        Start(BattleAction.Guard, (int)Math.Round(settings.GuardDuration * 10));
                        return default;
                    }
                }

                if (remaining > 0)
                    return default;

                switch (Action)
                {
                    case BattleAction.Charge:
                        Action = BattleAction.Attack;
                        return Fire(roll, fatigue);
                    case BattleAction.Attack:
                        if (shots > 0)
                            return Fire(roll, fatigue);
                        break;
                    case BattleAction.Heal:
                        Hp = Math.Min(MaxHp, Hp + 10 - 7 * fatigue);
                        recoveryCharges--;
                        break;
                    case BattleAction.Refill:
                        Ammo = Math.Min(MaxAmmo, Ammo + 4);
                        break;
                    case BattleAction.Guard:
                        Start(BattleAction.Wait, 1);
                        return default;
                    case BattleAction.Dodge:
                        // 回避直後の硬直には、遅い連射の後半が届く。
                        Start(BattleAction.Wait, 3);
                        return default;
                }

                float hpRatio = Hp / MaxHp;
                float ammoRatio = Ammo / (float)MaxAmmo;
                healing = recoveryCharges > 0 && (healing ? hpRatio < settings.HealEnd : hpRatio <= settings.HealStart && hpRatio < 1);
                refilling = (refilling ? ammoRatio < settings.RefillEnd : ammoRatio <= settings.RefillStart) && Ammo < MaxAmmo;
                if (healing)
                    Start(BattleAction.Heal, 8);
                else if (refilling || Ammo == 0)
                    Start(BattleAction.Refill, 5);
                else
                {
                    shots = Math.Min(Ammo, (int)settings.BurstShots);
                    Start(BattleAction.Charge, chargeTicks);
                }
                return default;
            }

            private Shot Fire(int roll, float fatigue)
            {
                Ammo--;
                shots--;
                remaining = shots > 0 ? 2 : 4 + (int)settings.BurstShots;
                float variation = 0.86f + roll * (0.28f / 255);
                bool piercing = settings.ChargeTime >= 0.9f && settings.BurstShots <= 2;
                float concentrated = (12f * settings.ChargeTime) / settings.BurstShots;
                float baseDamage = 7f - settings.BurstShots * 0.25f;
                return new Shot((baseDamage + concentrated) * (1 + 0.75f * fatigue) * variation, piercing);
            }

            private void Start(BattleAction action, int ticks)
            {
                Action = action;
                remaining = ticks;
            }

            public float Receive(Shot shot)
            {
                if (Action == BattleAction.Dodge)
                    return 0;
                float damage = shot.Damage;
                if (Action == BattleAction.Guard)
                    damage *= shot.Piercing ? 0.74f : 0.14f;
                Hp = Math.Max(0, Hp - damage);
                return damage;
            }
        }
    }
}
