using System;
using System.Collections.Generic;

namespace Paramon.Battle
{
public enum BattleAction
{
    Attack,
    Charge,
    Guard,
    Dodge,
    Heal,
    Refill,
    Wait,
    Move,
    Melee,
    Ability
}

public enum BattleElement
{
    Fire,
    Ice,
    Lightning
}

public readonly struct BattleProjectile
{
    public float FromX { get; }
    public float FromZ { get; }
    public float X { get; }
    public float Z { get; }
    public bool PlayerOwned { get; }
    public BattleElement Element { get; }

    internal BattleProjectile(float fromX, float fromZ, float x, float z, bool playerOwned,
                              BattleElement element)
    {
        FromX = fromX;
        FromZ = fromZ;
        X = x;
        Z = z;
        PlayerOwned = playerOwned;
        Element = element;
    }
}

public sealed class EnemyProfile
{
    public string Name { get; }
    public string Description { get; }
    public string Ability { get; }
    public int ModelIndex { get; }
    internal BattleSettings Settings { get; }

    internal EnemyProfile(string name, string description, string ability, int modelIndex,
                          BattleSettings settings)
    {
        Name = name;
        Description = description;
        Ability = ability;
        ModelIndex = modelIndex;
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
    public float PlayerX { get; internal set; }
    public float PlayerZ { get; internal set; }
    public float EnemyX { get; internal set; }
    public float EnemyZ { get; internal set; }
    public float PlayerFacing { get; internal set; }
    public float EnemyFacing { get; internal set; }
    public BattleElement PlayerElement { get; internal set; }
    public BattleElement EnemyElement { get; internal set; }
    public IReadOnlyList<BattleProjectile> Projectiles { get; internal set; }
}

public sealed class BattleStats
{
    public int Attacks { get; internal set; }
    public int Hits { get; internal set; }
    public int Dodges { get; internal set; }
    public int IncomingAttacks { get; internal set; }
    public float Healing { get; internal set; }
    public int EnergyDepletions { get; internal set; }
    public float HitRate => Attacks == 0 ? 0 : (float)Hits / Attacks;
    public float DodgeRate => IncomingAttacks == 0 ? 0 : (float)Dodges / IncomingAttacks;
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
    public BattleStats PlayerStats { get; }
    public BattleStats EnemyStats { get; }
    public IReadOnlyList<BattleFrame> Frames { get; }

    internal BattleResult(List<BattleFrame> frames, BattleStats playerStats, BattleStats enemyStats)
    {
        Frames = frames.AsReadOnly();
        PlayerStats = playerStats;
        EnemyStats = enemyStats;
    }
}

public static class BattleSimulation
{
    public const int MaxHp = 100;
    public const int MaxAmmo = 12;
    public const int FatigueStart = 160;
    public const int MaxTicks = 320;
    private const float ArenaLimit = 6;
    private const float MeleeReach = 2.05f;
    private const float HurtRadius = 0.48f;

    // 実演も本戦と同じ判断を使う。移動中か、攻撃を中断できる時だけ防御に移る。
    internal static BattleAction? Defense(BattleSettings settings, BattleAction current, float threat,
                                          int remaining, int ammo, int guardCooldown, int dodgeCooldown)
    {
        bool ready = remaining == 0 && (current == BattleAction.Wait || current == BattleAction.Move);
        bool canInterrupt = (current == BattleAction.Charge || current == BattleAction.Attack) &&
                            threat >= settings.InterruptThreshold;
        if (threat < settings.GuardThreshold || !(ready || canInterrupt))
            return null;
        if (dodgeCooldown == 0 && ammo >= DodgeCost(settings) &&
            (guardCooldown > 0 || settings.DodgeDistance >= 1.8f))
            return BattleAction.Dodge;
        if (guardCooldown == 0)
            return BattleAction.Guard;
        return null;
    }

    private static int Ticks(float seconds) => (int)Math.Round(seconds * 10);
    internal static int DodgeCost(BattleSettings settings) => 1 + settings.GetStep(5) / 4;
    internal static int DodgeTicks(float distance) => distance > 1.6f? 3 : 2;
    internal static int ChainDelay(int index) => 5 + index / 4;
    internal static int ChainCost(int index) => index < 8 ? 1 : 2;
    internal static float BoltStep(float charge) => 0.68f + charge * 0.56f;
    internal static float Healing(float duration) => 6 + duration * 15;
    internal static int Refill(float duration) => 2 + Ticks(duration);

    private static readonly string[] ModelNames = { "岩巨人", "機械狼", "ドラゴン", "植物", "アンドロイド",
                                                    "昆虫",   "深海",   "鳥",       "恐竜", "異星" };
    private static readonly string[] Abilities = { "岩の盾　守っている間のダメージを大きく減らす",
                                                   "地をかける足　すばやく間合いを変える",
                                                   "炎の息　炎の弾が広く届く",
                                                   "根の力　体力を回復するときに多く回復する",
                                                   "予備電池　エネルギーを多く補充する",
                                                   "羽ばたき　つづけてよけやすい",
                                                   "海の冷気　氷が当たると移動を長く遅くする",
                                                   "速い羽　飛ばした弾が早く届く",
                                                   "長い爪　少し遠くから近くの攻撃が当たる",
                                                   "光のひずみ　雷の弾が少し曲がって追いかける" };
    private static readonly BattleElement[] ModelElements = {
        BattleElement.Lightning, BattleElement.Ice,      BattleElement.Fire, BattleElement.Fire,
        BattleElement.Lightning, BattleElement.Fire,     BattleElement.Ice,  BattleElement.Lightning,
        BattleElement.Fire,      BattleElement.Lightning
    };
    private static readonly string[] TypeNames = { "先手", "大技", "守り", "横移動", "回復" };
    private static readonly string[] Descriptions = {
        "近づいて短い準備で何度も攻撃する", "距離を取り、長くためて強い弾を放つ",
        "早めにガードして連続攻撃をしのぐ", "大きく横へ動き、攻撃を避ける", "体力が減る前に回復し、長く戦う"
    };
    private static readonly int[,] TypeSteps = { { 2, 0, 4, 7, 6, 1, 1, 1, 2, 2 },
                                                 { 8, 8, 3, 7, 5, 3, 3, 3, 3, 6 },
                                                 { 4, 4, 3, 0, 0, 2, 7, 2, 4, 5 },
                                                 { 6, 3, 2, 2, 5, 9, 1, 2, 5, 6 },
                                                 { 5, 5, 2, 3, 2, 4, 4, 8, 8, 7 } };

    private static readonly int[,] PressureSteps = { { 1, 1, 6, 8, 7, 1, 2, 1, 3, 1 },
                                                     { 5, 9, 7, 6, 9, 5, 2, 7, 5, 0 },
                                                     { 7, 5, 6, 3, 2, 2, 8, 4, 5, 1 },
                                                     { 9, 4, 7, 5, 2, 9, 0, 7, 4, 1 },
                                                     { 3, 8, 5, 9, 6, 8, 7, 7, 1, 0 } };
    private static readonly int[,] CounterSteps = { { 0, 0, 9, 8, 8, 0, 1, 5, 4, 0 },
                                                    { 9, 9, 3, 8, 8, 2, 5, 9, 0, 8 },
                                                    { 6, 7, 5, 2, 2, 3, 6, 3, 5, 2 },
                                                    { 7, 8, 8, 3, 5, 8, 3, 4, 5, 0 },
                                                    { 5, 6, 8, 4, 2, 4, 4, 8, 8, 2 } };

    public static IReadOnlyList<EnemyProfile> Enemies { get; } = CreateEnemies();

    private static IReadOnlyList<EnemyProfile> CreateEnemies()
    {
        var enemies = new List<EnemyProfile>(ModelNames.Length * TypeNames.Length);
        for (int model = 0; model < ModelNames.Length; model++)
        {
            int[,] modelSteps = model < 2 ? TypeSteps : model < 6 ? PressureSteps : CounterSteps;
            for (int type = 0; type < TypeNames.Length; type++)
            {
                var settings = BattleSettings.Default();
                for (int index = 0; index < BattleSettings.ParameterCount; index++)
                    settings.SetStep(index, modelSteps[type, index]);
                enemies.Add(new EnemyProfile(ModelNames[model] + "・" + TypeNames[type], Descriptions[type],
                                             Abilities[model], model, settings));
            }
        }
        return enemies.AsReadOnly();
    }

    public static BattleResult Run(BattleSettings settings, int enemyIndex, int seed = 1)
    {
        EnemyProfile profile = Enemies[enemyIndex];
        return Simulate(settings, profile.Settings, seed, profile.ModelIndex);
    }

    public static BattleResult Run(BattleSettings settings, BattleSettings opponent, int seed = 1)
    {
        return Simulate(settings, opponent, seed, -1);
    }

    private static BattleResult Simulate(BattleSettings settings, BattleSettings opponent, int seed,
                                         int model)
    {
        uint random = unchecked((uint)seed) ^ 0x9E3779B9u;
        float spacing = 2.4f + Roll(ref random) * 0.8f;
        var player = new Fighter(settings.Normalized(), -1, new Point(-spacing, 0), 1);
        var enemy = new Fighter(opponent.Normalized(), model, new Point(spacing, 0), -1);
        var frames = new List<BattleFrame>(MaxTicks + 1) { Snapshot(0, player, enemy, 0, 0) };
        for (int tick = 1; tick <= MaxTicks; tick++)
        {
            Point playerStart = player.Position;
            Point enemyStart = enemy.Position;
            float playerThreat = player.Threat(enemyStart);
            float enemyThreat = enemy.Threat(playerStart);
            float variance = 0.55f + Roll(ref random) * 0.28f;
            float spread = (Roll(ref random) - 0.5f) * 0.18f;
            float fatigue = 1 + Math.Max(0, tick - FatigueStart) / 85f;
            bool playerMelee = player.Advance(enemyStart, enemyThreat, variance, spread, fatigue);
            bool enemyMelee = enemy.Advance(playerStart, playerThreat, variance, spread, fatigue);
            float playerDamage = enemy.Resolve(player, enemyMelee);
            float enemyDamage = player.Resolve(enemy, playerMelee);
            if (tick > 235)
            {
                float exhaustion = 0.45f + (tick - 235) * 0.04f;
                player.Hp = Math.Max(0, player.Hp - exhaustion);
                enemy.Hp = Math.Max(0, enemy.Hp - exhaustion);
            }
            frames.Add(Snapshot(tick, player, enemy, playerDamage, enemyDamage));
            if (player.Hp <= 0 || enemy.Hp <= 0)
                break;
        }
        return new BattleResult(frames, player.Stats, enemy.Stats);
    }

    private static float Roll(ref uint random)
    {
        random = unchecked(random * 1664525u + 1013904223u);
        return (random >> 8) / 16777216f;
    }

    private static BattleFrame Snapshot(int tick, Fighter player, Fighter enemy, float playerDamage,
                                        float enemyDamage)
    {
        IReadOnlyList<BattleProjectile> projectiles = Array.Empty<BattleProjectile>();
        if (player.Shots.Count + enemy.Shots.Count > 0)
        {
            var active = new List<BattleProjectile>(player.Shots.Count + enemy.Shots.Count);
            foreach (Shot shot in player.Shots)
                active.Add(shot.Snapshot(true));
            foreach (Shot shot in enemy.Shots)
                active.Add(shot.Snapshot(false));
            projectiles = active.AsReadOnly();
        }
        string message = string.Empty;
        if (playerDamage > 0)
            message = "味方が被弾";
        if (enemyDamage > 0)
            message = playerDamage > 0 ? "両者が被弾" : "相手が被弾";
        return new BattleFrame { Time = tick / 10f,
                                 PlayerHp = player.Hp,
                                 EnemyHp = enemy.Hp,
                                 Ammo = player.Ammo,
                                 EnemyAmmo = enemy.Ammo,
                                 PlayerAction = player.Action,
                                 EnemyAction = enemy.Action,
                                 PlayerHit = playerDamage > 0,
                                 EnemyHit = enemyDamage > 0,
                                 Event = message,
                                 PlayerX = player.Position.X,
                                 PlayerZ = player.Position.Z,
                                 EnemyX = enemy.Position.X,
                                 EnemyZ = enemy.Position.Z,
                                 PlayerFacing = player.Facing.Heading,
                                 EnemyFacing = enemy.Facing.Heading,
                                 PlayerElement = player.Element,
                                 EnemyElement = enemy.Element,
                                 Projectiles = projectiles };
    }

    private readonly struct Point
    {
        public readonly float X;
        public readonly float Z;
        public float LengthSquared => X * X + Z * Z;
        public float Length => (float)Math.Sqrt(LengthSquared);
        public float Heading => (float)(Math.Atan2(X, Z) * (180 / Math.PI));
        public Point Side => new Point(-Z, X);

        public Point(float x, float z)
        {
            X = x;
            Z = z;
        }

        public Point Unit(Point fallback)
        {
            float length = Length;
            return length < 0.0001f ? fallback : this * (1 / length);
        }

        public static Point operator +(Point a, Point b) => new Point(a.X + b.X, a.Z + b.Z);
        public static Point operator -(Point a, Point b) => new Point(a.X - b.X, a.Z - b.Z);
        public static Point operator *(Point a, float factor) => new Point(a.X * factor, a.Z *factor);
        public static float Dot(Point a, Point b) => a.X * b.X + a.Z * b.Z;
    }

    private sealed class Shot
    {
        public Point Previous;
        public Point Position;
        public Point Direction;
        public float Speed;
        public float Damage;
        public float Radius;
        public int Life = 16;
        public BattleElement Element;
        public bool Evaded;

        public BattleProjectile Snapshot(bool playerOwned) => new BattleProjectile(Previous.X, Previous.Z,
                                                                                   Position.X, Position.Z,
                                                                                   playerOwned, Element);
    }

    private sealed class Fighter
    {
        private readonly BattleSettings settings;
        private readonly int model;
        private readonly int chargeTicks;
        private int remaining;
        private int burst;
        private int guardCooldown;
        private int dodgeCooldown;
        private int iceTicks;
        private int approachTicks;
        private int heals = 2;
        private Point dodgeStep;
        private Point dodgeOrigin;
        private Point aim;
        private float meleeDamage;
        private bool dodgeSide;

        public float Hp = MaxHp;
        public int Ammo = MaxAmmo;
        public BattleAction Action = BattleAction.Wait;
        public Point Position;
        public Point Facing;
        public BattleElement Element;
        public readonly List<Shot> Shots = new List<Shot>(4);
        public readonly BattleStats Stats = new BattleStats();
        private float Reach => model == 8 ? MeleeReach + 0.6f : MeleeReach;
        private int ChainIndex => (int)settings.BurstShots - burst;
        private float ChainPower => 1f / (1 + Math.Max(0, ChainIndex - 2) * 0.18f);
        private float BoltDamage => 6.5f + 11f * settings.ChargeTime;

        public Fighter(BattleSettings settings, int model, Point position, int side)
        {
            this.settings = settings;
            this.model = model;
            Position = position;
            Facing = new Point(side, 0);
            chargeTicks = Ticks(settings.ChargeTime);
            Element = model < 0 ? settings.PlayerElement() : ModelElements[model];
        }

        public float Threat(Point target)
        {
            float threat = 0;
            if (Action == BattleAction.Charge && remaining <= 2)
                threat = (target - Position).Length <= Reach ? 14 : BoltDamage;
            foreach (Shot shot in Shots)
            {
                Point difference = target - shot.Position;
                float along = Point.Dot(difference, shot.Direction);
                float across = Math.Abs(Point.Dot(difference, shot.Direction.Side));
                if (along >= 0 && along <= shot.Speed * 2.4f && across < shot.Radius + HurtRadius)
                    threat = Math.Max(threat, shot.Damage);
            }
            return threat;
        }

        public bool Advance(Point target, float threat, float variance, float spread, float fatigue)
        {
            guardCooldown = Math.Max(0, guardCooldown - 1);
            dodgeCooldown = Math.Max(0, dodgeCooldown - 1);
            iceTicks = Math.Max(0, iceTicks - 1);
            remaining = Math.Max(0, remaining - 1);
            Point difference = target - Position;
            float distance = difference.Length;
            Facing = difference.Unit(Facing);

            BattleAction? defense =
                Defense(settings, Action, threat, remaining, Ammo, guardCooldown, dodgeCooldown);
            if (defense == BattleAction.Dodge)
            {
                Point sideways = Facing.Side * (dodgeSide ? -1 : 1);
                dodgeSide = !dodgeSide;
                Point intended = Position + sideways * settings.DodgeDistance;
                if (Math.Abs(intended.X) > ArenaLimit || Math.Abs(intended.Z) > ArenaLimit)
                    sideways = sideways * -1;
                dodgeOrigin = Position;
                Spend(DodgeCost(settings));
                dodgeCooldown = model == 5 ? 11 : 16 + settings.GetStep(5);
                int steps = DodgeTicks(settings.DodgeDistance);
                dodgeStep = sideways * (settings.DodgeDistance / steps);
                Move(dodgeStep);
                Start(BattleAction.Dodge, steps);
                return false;
            }
            if (defense == BattleAction.Guard)
            {
                int ticks = Ticks(settings.GuardDuration);
                guardCooldown = ticks + 6;
                Start(BattleAction.Guard, ticks);
                return false;
            }

            if (remaining > 0)
            {
                if (Action == BattleAction.Dodge)
                    Move(dodgeStep);
                return false;
            }

            switch (Action)
            {
            case BattleAction.Charge:
                burst = (int)settings.BurstShots;
                if (distance <= Reach)
                    return Swing(variance, fatigue);
                Fire(variance, spread, fatigue);
                return false;
            case BattleAction.Melee:
            case BattleAction.Attack:
                if (burst > 0 && Ammo >= ChainCost(ChainIndex))
                {
                    if (distance <= Reach)
                        return Swing(variance, fatigue);
                    aim = Facing;
                    Fire(variance, spread, fatigue);
                    return false;
                }
                break;
            case BattleAction.Heal:
                float recovered =
                    Math.Min(MaxHp - Hp, Healing(settings.HealDuration) * (model == 3 ? 1.35f : 1));
                Hp += recovered;
                Stats.Healing += recovered;
                break;
            case BattleAction.Refill:
                Ammo = Math.Min(MaxAmmo, Ammo + Refill(settings.RefillDuration) + (model == 4 ? 2 : 0));
                break;
            }

            if (heals > 0 && Hp <= settings.HealStart && Hp <= MaxHp - 7 && Ammo >= 2)
            {
                heals--;
                Spend(2);
                Start(BattleAction.Heal, Ticks(settings.HealDuration));
            }
            else if (Ammo <= 2)
                Start(BattleAction.Refill, Ticks(settings.RefillDuration));
            else if (Math.Abs(distance - settings.PreferredDistance) > 0.48f && approachTicks < 5)
            {
                approachTicks++;
                float speed = model == 1 ? 0.45f : 0.34f;
                float walk = Math.Min(speed, Math.Abs(distance - settings.PreferredDistance));
                Point direction = Facing * (distance > settings.PreferredDistance ? 1 : -1);
                Point previous = Position;
                Move(direction * (iceTicks > 0 ? walk * 0.55f : walk));
                if ((Position - previous).LengthSquared < 0.0025f)
                    StartCharge();
                else
                    Start(BattleAction.Move, 1);
            }
            else
                StartCharge();
            return false;
        }

        private void StartCharge()
        {
            approachTicks = 0;
            aim = Facing;
            Start(BattleAction.Charge, chargeTicks);
        }

        private void Start(BattleAction action, int ticks)
        {
            Action = action;
            remaining = ticks;
        }

        private void Move(Point offset)
        {
            Point next = Position + offset;
            float length = next.Length;
            Position = length > ArenaLimit ? next * (ArenaLimit / length) : next;
        }

        private void Spend(int cost)
        {
            Ammo -= cost;
            if (Ammo == 0)
                Stats.EnergyDepletions++;
        }

        private bool Swing(float variance, float fatigue)
        {
            Spend(ChainCost(ChainIndex));
            int delay = ChainDelay(ChainIndex);
            float power = ChainPower;
            burst--;
            Stats.Attacks++;
            aim = Facing;
            meleeDamage = (8 + 8 * settings.ChargeTime) * variance * fatigue * power;
            Start(BattleAction.Melee, delay);
            return true;
        }

        private void Fire(float variance, float spread, float fatigue)
        {
            Spend(ChainCost(ChainIndex));
            int delay = ChainDelay(ChainIndex);
            float power = ChainPower;
            burst--;
            Stats.Attacks++;
            Point heading = (aim + aim.Side * spread).Unit(aim);
            Shots.Add(new Shot { Position = Position + heading * 0.48f, Direction = heading,
                                 Element = Element,
                                 Speed = BoltStep(settings.ChargeTime) * (model == 7 ? 1.4f : 1),
                                 Damage = BoltDamage * variance * fatigue * power *
                                          (Element == BattleElement.Fire ? 1.1f : 1),
                                 Radius = model == 2                           ? 0.40f
                                          : Element == BattleElement.Lightning ? 0.14f
                                                                               : 0.22f });
            Start(BattleAction.Attack, delay);
        }

        public float Resolve(Fighter target, bool swing)
        {
            float damage = 0;
            if (swing)
            {
                Point difference = target.Position - Position;
                bool hit = difference.Length <= Reach && Point.Dot(difference.Unit(aim), aim) >= 0.65f;
                Point beforeDodge = target.dodgeOrigin - Position;
                bool evaded = target.Action == BattleAction.Dodge && beforeDodge.Length <= Reach &&
                              Point.Dot(beforeDodge.Unit(aim), aim) >= 0.65f;
                damage += Contact(target, hit, meleeDamage, null, evaded);
            }

            for (int index = Shots.Count - 1; index >= 0; index--)
            {
                Shot shot = Shots[index];
                Point difference = target.Position - shot.Position;
                if (model == 9 && shot.Element == BattleElement.Lightning)
                    shot.Direction =
                        (shot.Direction + difference.Unit(shot.Direction) * 0.18f).Unit(shot.Direction);
                bool hit = Intersects(shot, difference);
                if (target.Action == BattleAction.Dodge &&
                    Intersects(shot, target.dodgeOrigin - shot.Position))
                    shot.Evaded = true;
                shot.Previous = shot.Position;
                shot.Position += shot.Direction * shot.Speed;
                if (hit || --shot.Life == 0 || shot.Position.LengthSquared > 64)
                {
                    damage += Contact(target, hit, shot.Damage, shot.Element, shot.Evaded);
                    Shots.RemoveAt(index);
                }
            }

            target.Hp = Math.Max(0, target.Hp - damage);
            return damage;
        }

        private static bool Intersects(Shot shot, Point difference)
        {
            float along = Math.Max(0, Math.Min(shot.Speed, Point.Dot(difference, shot.Direction)));
            Point nearest = difference - shot.Direction * along;
            float radius = shot.Radius + HurtRadius;
            return nearest.LengthSquared <= radius * radius;
        }

        private float Contact(Fighter target, bool hit, float damage, BattleElement? element, bool evaded)
        {
            target.Stats.IncomingAttacks++;
            if (!hit)
            {
                if (evaded)
                    target.Stats.Dodges++;
                return 0;
            }

            Stats.Hits++;
            if (element == BattleElement.Ice)
                target.iceTicks = model == 6 ? 14 : 7;
            if (target.Action != BattleAction.Guard)
                return damage;
            if (element == BattleElement.Lightning)
                return damage * 0.62f;
            return damage * (target.model == 0 ? 0.18f : 0.32f);
        }
    }
}
}
