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

public enum BattleAttackPhase
{
    Warning,
    Active
}

public enum BattleAttackShape
{
    Line,
    Circle,
    Cone,
    Ring
}

public readonly struct BattleAttack
{
    public int ModelIndex { get; }
    public BattleAttackPhase Phase { get; }
    public BattleAttackShape Shape { get; }
    public float FromX { get; }
    public float FromZ { get; }
    public float X { get; }
    public float Z { get; }
    public float Radius { get; }
    public float InnerRadius { get; }
    public float Height { get; }

    internal BattleAttack(int modelIndex, BattleAttackPhase phase, BattleAttackShape shape, float fromX,
                          float fromZ, float x, float z, float radius, float innerRadius, float height)
    {
        ModelIndex = modelIndex;
        Phase = phase;
        Shape = shape;
        FromX = fromX;
        FromZ = fromZ;
        X = x;
        Z = z;
        Radius = radius;
        InnerRadius = innerRadius;
        Height = height;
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
    public IReadOnlyList<BattleAttack> EnemyAttacks { get; internal set; }
    public bool EnemyHidden { get; internal set; }
    public float EnemyHeight { get; internal set; }
}

public sealed class BattleStats
{
    public int Attacks { get; internal set; }
    public int Hits { get; internal set; }
    public int Dodges { get; internal set; }
    public int Blocks { get; internal set; }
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
    public List<Decision> Decisions { get; }
    public List<Decision> EnemyDecisions { get; }

    internal BattleResult(List<BattleFrame> frames, BattleStats playerStats, BattleStats enemyStats,
                          List<Decision> decisions, List<Decision> enemyDecisions)
    {
        Frames = frames.AsReadOnly();
        PlayerStats = playerStats;
        EnemyStats = enemyStats;
        Decisions = decisions;
        EnemyDecisions = enemyDecisions;
    }
}

public static class BattleSimulation
{
    public const int RulesVersion = 3;
    public const int MaxHp = 100;
    public const int MaxAmmo = 12;
    public const int FatigueStart = 80;
    private const int ExhaustionStart = 180;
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

    private sealed class EnemyMove
    {
        public readonly string Name;
        public readonly string Ability;
        public readonly string Description;
        public readonly BattleElement Element;
        public readonly int Windup;
        public readonly int Recovery;
        public readonly float Damage;
        public readonly BattleSettings Settings = BattleSettings.Default();

        public EnemyMove(string name, string ability, string description, BattleElement element, int windup,
                         int recovery, float damage, params int[] steps)
        {
            Name = name;
            Ability = ability;
            Description = description;
            Element = element;
            Windup = windup;
            Recovery = recovery;
            Damage = damage;
            for (int index = 0; index < steps.Length; index++)
                Settings.SetStep(index, steps[index]);
        }
    }

    private static readonly EnemyMove[] EnemyMoves = {
        new EnemyMove("岩の巨人", "地割れ", "細長い地割れ", BattleElement.Lightning, 6, 4, 22, 7, 3, 2, 3, 2,
                      1, 8, 3, 4, 1),
        new EnemyMove("マシンウルフ", "飛びかかり", "まっすぐ飛びかかる", BattleElement.Ice, 3, 8, 19, 4, 3,
                      2, 7, 6, 4, 3, 0, 3, 1),
        new EnemyMove("ドラゴン", "火炎の息", "扇に広がる炎", BattleElement.Fire, 5, 6, 20, 1, 3, 2, 5, 4, 2,
                      3, 1, 3, 2),
        new EnemyMove("植物", "発芽", "種が遅れてはじける", BattleElement.Fire, 4, 7, 13, 9, 3, 2, 4, 3, 3, 5,
                      4, 5, 2),
        new EnemyMove("アンドロイド", "照準レーザー", "照準を固定して撃つ", BattleElement.Lightning, 8, 4, 14,
                      8, 3, 2, 3, 3, 2, 4, 2, 4, 1),
        new EnemyMove("昆虫", "針の連射", "動きを追って針を三連射", BattleElement.Fire, 3, 4, 8, 5, 3, 2, 4,
                      3, 8, 2, 4, 3, 1),
        new EnemyMove("深海", "氷の波", "幅広い氷の波", BattleElement.Ice, 6, 4, 14, 8, 3, 2, 2, 2, 2, 6, 2,
                      4, 1),
        new EnemyMove("鳥", "羽の斉射", "左右の斜め方向から羽を飛ばす", BattleElement.Lightning, 6, 4, 14, 7,
                      3, 2, 4, 7, 5, 2, 2, 3, 1),
        new EnemyMove("恐竜", "噛みつき", "目の前を噛みつく", BattleElement.Fire, 3, 4, 22, 0, 3, 2, 6, 3, 2,
                      4, 1, 3, 1),
        new EnemyMove("エイリアン", "追尾球", "ゆるく曲がって追う球", BattleElement.Lightning, 3, 6, 16, 7, 3,
                      2, 3, 2, 8, 2, 4, 4, 1),
        new EnemyMove("カニ", "双ハサミ", "左右のハサミで挟む", BattleElement.Ice, 5, 3, 19, 4, 3, 2, 4, 3, 0,
                      7, 1, 4, 1),
        new EnemyMove("クラゲ", "電撃の輪", "外へ広がる電撃の輪", BattleElement.Lightning, 4, 7, 29, 3, 3, 2,
                      4, 3, 3, 5, 2, 4, 1),
        new EnemyMove("マンタ", "十字光", "十字に伸びる光", BattleElement.Lightning, 6, 4, 18, 2, 3, 2, 6, 2,
                      7, 3, 2, 4, 1),
        new EnemyMove("サソリ", "尾の一撃", "しっぽから毒を投げる", BattleElement.Fire, 6, 7, 24, 8, 3, 2, 6,
                      3, 0, 4, 2, 4, 1),
        new EnemyMove("キノコ", "分裂胞子", "ゆっくり進む胞子が分かれる", BattleElement.Fire, 6, 4, 25, 4, 3,
                      2, 4, 3, 3, 4, 3, 5, 1),
        new EnemyMove("コブラ", "蛇行毒", "左右に曲がる毒", BattleElement.Ice, 4, 5, 19, 5, 3, 2, 4, 4, 4, 3,
                      2, 4, 1),
        new EnemyMove("カメ", "甲羅スピン", "前進しながら甲羅で押す", BattleElement.Ice, 5, 7, 25, 1, 3, 2, 4,
                      4, 3, 7, 4, 4, 1),
        new EnemyMove("コウモリ", "二連音波", "間を空けて音波を二発", BattleElement.Lightning, 5, 8, 12, 5, 3,
                      2, 3, 5, 5, 2, 1, 3, 1),
        new EnemyMove("イカ", "墨だまり", "何度も当たる墨だまり", BattleElement.Ice, 5, 6, 9, 5, 3, 2, 5, 3,
                      3, 3, 3, 4, 1),
        new EnemyMove("サメ", "水中突進", "水に潜って直線を突き抜ける", BattleElement.Ice, 6, 4, 34, 4, 3, 2,
                      5, 4, 4, 3, 2, 4, 1),
        new EnemyMove("ランタン", "回る灯", "周りを回る灯", BattleElement.Fire, 4, 10, 20, 1, 3, 2, 2, 2, 4,
                      5, 4, 4, 1),
        new EnemyMove("ドリル", "直線貫通", "まっすぐ進む太いドリル", BattleElement.Lightning, 5, 6, 15, 8, 3,
                      2, 6, 4, 0, 4, 2, 4, 1),
        new EnemyMove("マグネット", "引き寄せ", "引き寄せてから中心が光る", BattleElement.Lightning, 6, 10,
                      24, 4, 3, 2, 2, 2, 1, 6, 2, 4, 1),
        new EnemyMove("コマ", "跳ねコマ", "地面と壁で跳ねながら進む", BattleElement.Fire, 4, 7, 24, 5, 3, 2,
                      3, 5, 9, 2, 3, 4, 1),
        new EnemyMove("サボテン", "トゲの輪", "八方へトゲを飛ばす", BattleElement.Fire, 5, 4, 27, 2, 3, 2, 3,
                      2, 3, 4, 2, 4, 1),
        new EnemyMove("ユニコーン", "角の槍", "角の先から細い線を突く", BattleElement.Lightning, 6, 4, 14, 3,
                      3, 2, 4, 5, 7, 5, 2, 4, 1),
        new EnemyMove("オバケ", "ふい打ち", "消えてから狙った場所に現れる", BattleElement.Ice, 6, 6, 23, 5, 3,
                      2, 5, 4, 2, 3, 3, 4, 1),
        new EnemyMove("スライム", "大ジャンプ", "飛び上がって着地で攻撃", BattleElement.Ice, 5, 6, 16, 5, 3,
                      2, 4, 4, 2, 5, 2, 4, 1),
        new EnemyMove("トルネード", "竜巻", "ゆっくり動く竜巻を出す", BattleElement.Ice, 7, 7, 24, 7, 3, 2, 6,
                      2, 8, 5, 2, 4, 1),
        new EnemyMove("時計フクロウ", "時間差の針", "長針のあとに短針が来る", BattleElement.Lightning, 4, 3,
                      22, 7, 3, 2, 5, 3, 5, 4, 2, 4, 1),
    };

    public static IReadOnlyList<EnemyProfile> Enemies { get; } = CreateEnemies();

    private static IReadOnlyList<EnemyProfile> CreateEnemies()
    {
        var enemies = new List<EnemyProfile>(EnemyMoves.Length);
        for (int index = 0; index < EnemyMoves.Length; index++)
        {
            EnemyMove move = EnemyMoves[index];
            enemies.Add(
                new EnemyProfile(move.Name, move.Description, move.Ability, index + 1, move.Settings));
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
        return Simulate(settings, opponent, seed, 0);
    }

    public static BattleResult Train(BattleSettings player, int enemyIndex, BattleSettings opponent, int seed,
                                     Dqn trainer)
    {
        if (opponent != null)
            return Simulate(player, opponent, seed, 0, trainer: trainer);
        EnemyProfile rival = Enemies[enemyIndex];
        return Simulate(player, rival.Settings, seed, rival.ModelIndex, trainer: trainer);
    }

    internal static BattleResult Practice(int enemyIndex, int seed, RewardTraining.Episode training)
    {
        var rival = Enemies[enemyIndex];
        return Simulate(BattleSettings.Default(), rival.Settings, seed, rival.ModelIndex, training);
    }

    private static BattleResult Simulate(BattleSettings settings, BattleSettings opponent, int seed,
                                         int model, RewardTraining.Episode training = null,
                                         Dqn trainer = null)
    {
        uint random = unchecked((uint)seed) ^ 0x9E3779B9u;
        float spacing = 2.4f + Roll(ref random) * 0.8f;
        bool learningRules = trainer != null || settings.HasBrain || opponent.HasBrain;
        var player = new Fighter(settings.Normalized(), 0, new Point(-spacing, 0), 1, training, learningRules,
                                 trainer);
        var enemy = new Fighter(opponent.Normalized(), model, new Point(spacing, 0), -1,
                                learningRules: learningRules);
        var decisions = new List<Decision>();
        var enemyDecisions = new List<Decision>();
        var frames = new List<BattleFrame>(MaxTicks + 1) { Snapshot(0, player, enemy, 0, 0) };
        for (int tick = 1; tick <= MaxTicks; tick++)
        {
            Point playerStart = player.Position;
            Point enemyStart = enemy.Position;
            // 同時にため終わる2人が、互いの予告だけで攻撃を取り消し続けるのを防ぐ。
            bool simultaneous = player.ChargingTogether(enemy);
            float playerThreat = player.Threat(enemyStart, simultaneous);
            float enemyThreat = enemy.Threat(playerStart, simultaneous);
            float variance = 0.55f + Roll(ref random) * 0.28f;
            float spread = (Roll(ref random) - 0.5f) * 0.18f;
            float fatigue = learningRules ? 1 : 1 + Math.Max(0, tick - FatigueStart) / 32f;
            player.Tick = tick;
            enemy.Tick = tick;
            Decision playerDecision = player.Decide(enemy, enemyThreat);
            Decision enemyDecision = enemy.Decide(player, playerThreat);
            if (playerDecision != null)
                decisions.Add(playerDecision);
            if (enemyDecision != null)
                enemyDecisions.Add(enemyDecision);
            Point playerDodge = playerDecision?.Action == AgentAction.Dodge
                                    ? player.AgentDodgeDirection(enemy, enemyStart)
                                    : default;
            Point enemyDodge = enemyDecision?.Action == AgentAction.Dodge
                                   ? enemy.AgentDodgeDirection(player, playerStart)
                                   : default;
            if (tick % 10 == 0)
                trainer?.Earn(tick, 23);
            bool playerMelee = player.Advance(enemyStart, enemyThreat, variance, spread, fatigue, enemy,
                                              playerDecision, playerDodge);
            bool enemyMelee = enemy.Advance(playerStart, playerThreat, variance, spread, fatigue,
                                            decision: enemyDecision, agentDodge: enemyDodge);
            float playerDamage = enemy.Resolve(player, enemyMelee);
            float enemyDamage = player.Resolve(enemy, playerMelee);
            if (!learningRules && tick > ExhaustionStart)
            {
                float exhaustion = 0.45f + (tick - ExhaustionStart) * 0.04f;
                player.Hp = Math.Max(0, player.Hp - exhaustion);
                enemy.Hp = Math.Max(0, enemy.Hp - exhaustion);
            }
            frames.Add(Snapshot(tick, player, enemy, playerDamage, enemyDamage));
            if (player.Hp <= 0 || enemy.Hp <= 0)
                break;
        }
        trainer?.Finish(player.Tick);
        return new BattleResult(frames, player.Stats, enemy.Stats, decisions, enemyDecisions);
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
                                 Projectiles = projectiles,
                                 EnemyAttacks = enemy.AttackSnapshot(),
                                 EnemyHidden = enemy.Hidden,
                                 EnemyHeight = enemy.Height };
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

        public Point Rotate(float radians)
        {
            float cosine = (float)Math.Cos(radians);
            float sine = (float)Math.Sin(radians);
            return this * cosine + Side * sine;
        }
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

    private enum StrikeMotion
    {
        Still,
        Straight,
        Homing,
        Arc,
        Split,
        Serpentine,
        Bounce,
        Orbit,
        Vortex,
        Pull
    }

    private sealed class Strike
    {
        public BattleAttackShape Shape;
        public StrikeMotion Motion;
        public Point From;
        public Point To;
        public Point Origin;
        public Point Direction;
        public float Radius;
        public float InnerRadius;
        public float Damage;
        public float Speed;
        public float Height;
        public int Age;
        public int Life;
        public int Delay;
        public int PulseInterval;
        public bool ExpireOnHit;
        public bool Evaded;
        public bool Harmless;

        public bool CanWarn => !Harmless && (Delay == 0 || Age + 2 >= Delay);
        public bool IsWarning => Age < Delay;

        public BattleAttack Snapshot(int model, BattleAttackPhase phase)
        {
            return new BattleAttack(model, phase, Shape, From.X, From.Z, To.X, To.Z, Radius, InnerRadius,
                                    Height);
        }

        public bool ProjectedContact(Point target)
        {
            if (Speed <= 0)
                return false;
            Point difference = target - To;
            float ahead = Point.Dot(difference, Direction);
            float across = Math.Abs(Point.Dot(difference, Direction.Side));
            return ahead > 0 && ahead <= Speed * 2 && across <= Radius + HurtRadius;
        }

        public bool Covers(Point target)
        {
            Point axis = To - From;
            Point offset = target - From;
            float length = axis.Length;
            if (Shape == BattleAttackShape.Circle || Shape == BattleAttackShape.Ring)
            {
                float distance = (target - To).Length;
                return distance <= Radius + HurtRadius && distance >= InnerRadius - HurtRadius;
            }

            Point forward = axis.Unit(new Point(1, 0));
            float along = Point.Dot(offset, forward);
            if (Shape == BattleAttackShape.Cone)
            {
                float across = Math.Abs(Point.Dot(offset, forward.Side));
                return along >= -HurtRadius && along <= length + HurtRadius &&
                       across <= Radius * Math.Max(0, Math.Min(length, along)) / length + HurtRadius;
            }

            Point nearest = offset - forward * Math.Max(0, Math.Min(length, along));
            float reach = Radius + HurtRadius;
            return nearest.LengthSquared <= reach * reach;
        }
    }

    private sealed class Fighter
    {
        private readonly BattleSettings settings;
        private readonly RewardTraining.Episode training;
        private readonly bool trained;
        private readonly bool learningRules;
        private readonly bool usesAgent;
        private readonly Dqn trainer;
        private AgentAction previousAction = AgentAction.Side;
        private bool previousDodgeRight;
        private int hitStreak;
        private int receivedStreak;
        private int lastDodgeSuccess = -100;
        private int lastGuardSuccess = -100;
        private int lastAttack = -100;
        public int Tick;
        private readonly int model;
        private readonly int chargeTicks;
        private readonly EnemyMove enemyMove;
        private readonly List<Strike> strikes = new List<Strike>();
        private readonly List<Strike> warnings = new List<Strike>();
        private Point attackOrigin;
        private Point attackTarget;
        private int attackTick;
        private bool mobilityHit;
        private Strike[] attackWarnings = Array.Empty<Strike>();
        private readonly List<BattleAttack> displayedStrikes = new List<BattleAttack>();
        private float attackDamage;

        public bool Hidden { get; private set; }
        public float Height { get; private set; }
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
        private const float Reach = MeleeReach;
        private int ChainIndex => (int)settings.BurstShots - burst;
        private float ChainPower => 1f / (1 + Math.Max(0, ChainIndex - 2) * 0.18f);
        private float BoltDamage => 6.5f + 11f * settings.ChargeTime;

        public Fighter(BattleSettings settings, int model, Point position, int side,
                       RewardTraining.Episode training = null, bool learningRules = false, Dqn trainer = null)
        {
            this.settings = settings;
            this.training = training;
            trained = settings.Trained;
            this.learningRules = learningRules;
            this.trainer = trainer;
            usesAgent = trainer != null || settings.HasBrain;
            this.model = model;
            Position = position;
            Facing = new Point(side, 0);
            chargeTicks = Ticks(settings.ChargeTime);
            enemyMove = model == 0 ? null : EnemyMoves[model - 1];
            Element = enemyMove == null ? settings.PlayerElement() : enemyMove.Element;
        }

        public bool ChargingTogether(Fighter other) => Action == BattleAction.Charge
                                                       && other.Action == BattleAction.Charge
                                                       && remaining == other.remaining;

        public float Threat(Point target, bool simultaneous)
        {
            float threat = 0;
            if (!simultaneous && Action == BattleAction.Charge && remaining <= 2)
                threat = (target - Position).Length <= Reach ? 14 : BoltDamage;
            foreach (Shot shot in Shots)
            {
                Point difference = target - shot.Position;
                float along = Point.Dot(difference, shot.Direction);
                float across = Math.Abs(Point.Dot(difference, shot.Direction.Side));
                if (along >= 0 && along <= shot.Speed * 2.4f && across < shot.Radius + HurtRadius)
                    threat = Math.Max(threat, shot.Damage);
            }
            if (remaining <= 2)
                foreach (Strike warning in warnings)
                    if (warning.Covers(target))
                        threat = Math.Max(threat, warning.Damage);
            foreach (Strike strike in strikes)
                if (strike.CanWarn && (strike.Covers(target) || strike.ProjectedContact(target)))
                    threat = Math.Max(threat, strike.Damage);
            return threat;
        }

        private Point DodgeDirection(Point position, Point facing, Point sideways, float distance)
        {
            Point best = sideways;
            float leastDanger = DodgeDanger(ClampToArena(position + best * distance));
            foreach (Point direction in new[] { sideways * -1, facing * -1, facing })
            {
                float danger = DodgeDanger(ClampToArena(position + direction * distance));
                if (danger < leastDanger)
                {
                    leastDanger = danger;
                    best = direction;
                }
            }
            return best;
        }

        private float DodgeDanger(Point target)
        {
            float total = 0;
            foreach (Strike warning in warnings)
                if (warning.Covers(target))
                    total += warning.Damage;
            foreach (Strike strike in strikes)
                if (strike.CanWarn && (strike.Covers(target) || strike.ProjectedContact(target)))
                    total += strike.Damage;
            return total;
        }

        private float AgentDodgeDanger(Point target)
        {
            float danger = DodgeDanger(target);
            foreach (Shot shot in Shots)
                if (Intersects(shot, target - shot.Position))
                    danger += shot.Damage;
            return danger;
        }

        private bool Charging =>
            Action == BattleAction.Charge || (Action == BattleAction.Ability && attackTick == 0);

        public Decision Decide(Fighter other, float threat)
        {
            if (!usesAgent || remaining > 1 || Action == BattleAction.Refill || Action == BattleAction.Charge)
                return null;

            Point offset = other.Position - Position;
            bool canDodge = dodgeCooldown <= 1 && Ammo >= DodgeCost(settings);
            int mask = Dqn.LegalMask(Ammo, MaxAmmo, guardCooldown <= 1, canDodge);

            Point projectile = default;
            Point velocity = default;
            float nearest = float.PositiveInfinity;
            foreach (Shot shot in other.Shots)
            {
                Point relative = shot.Position - Position;
                if (relative.LengthSquared >= nearest)
                    continue;
                nearest = relative.LengthSquared;
                projectile = relative;
                velocity = shot.Direction * shot.Speed;
            }

            foreach (Strike strike in other.strikes)
            {
                if (strike.Speed <= 0 || strike.IsWarning || strike.Harmless)
                    continue;
                Point relative = strike.To - Position;
                if (relative.LengthSquared >= nearest)
                    continue;
                nearest = relative.LengthSquared;
                projectile = relative;
                velocity = strike.Direction * strike.Speed;
            }

            float[] state = { Hp / MaxHp,
                              other.Hp / MaxHp,
                              Ammo / (float)MaxAmmo,
                              other.Ammo / (float)MaxAmmo,
                              offset.Length / (2 * ArenaLimit),
                              Math.Min(1, threat / 25),
                              other.Charging ? 1 : 0,
                              other.Action == BattleAction.Refill ? 1 : 0,
                              Position.X / ArenaLimit,
                              Position.Z / ArenaLimit,
                              other.Position.X / ArenaLimit,
                              other.Position.Z / ArenaLimit,
                              projectile.X / (2 * ArenaLimit),
                              projectile.Z / (2 * ArenaLimit),
                              velocity.X,
                              velocity.Z,
                              (int)previousAction / (float)(Dqn.ActionCount - 1),
                              (int)other.previousAction / (float)(Dqn.ActionCount - 1),
                              (MaxTicks - Tick) / (float)MaxTicks,
                              canDodge ? 1 : 0 };
            return trainer != null ? trainer.Choose(Tick, state, mask)
                                   : Dqn.Evaluate(settings.Weights, Tick, state, mask);
        }

        public Point AgentDodgeDirection(Fighter other, Point target)
        {
            Point forward = (target - Position).Unit(Facing);
            Point best = forward.Side * (previousDodgeRight ? -1 : 1);
            float leastDanger =
                other.AgentDodgeDanger(ClampToArena(Position + best * settings.DodgeDistance));
            foreach (Point direction in new[] { best * -1, forward * -1, forward })
            {
                float danger =
                    other.AgentDodgeDanger(ClampToArena(Position + direction * settings.DodgeDistance));
                if (danger < leastDanger)
                {
                    leastDanger = danger;
                    best = direction;
                }
            }
            return best;
        }

        private bool AdvanceAgent(Point target, Decision decision, Point agentDodge, float variance,
                                  float spread)
        {
            if (remaining > 0)
            {
                if (Action == BattleAction.Dodge)
                    Move(dodgeStep);
                return false;
            }
            if (Action == BattleAction.Charge)
                return AgentAttack(target, variance, spread, true);
            if (Action == BattleAction.Refill)
            {
                RefillAmmo();
                Start(BattleAction.Wait, 1);
                return false;
            }

            previousAction = decision.Action;
            switch (decision.Action)
            {
            case AgentAction.Approach:
            case AgentAction.Retreat:
            case AgentAction.Side:
                Point direction = Facing;
                if (decision.Action == AgentAction.Retreat)
                    direction = Facing * -1;
                if (decision.Action == AgentAction.Side)
                {
                    direction = Facing.Side;
                    if ((Position + direction * 0.64f).Length > ArenaLimit)
                        direction = direction * -1;
                }
                Point start = Position;
                Move(direction * (iceTicks > 0 ? 0.35f : 0.64f));
                if ((Position - start).LengthSquared > 0.0025f)
                    trainer?.Earn(Tick, 10 + (int)decision.Action);
                if (Math.Abs((target - start).Length - (target - Position).Length) < 0.09f)
                    trainer?.Earn(Tick, 13);
                Start(BattleAction.Move, 2);
                return false;
            case AgentAction.Attack:
                aim = Facing;
                return AgentAttack(target, variance, spread, false);
            case AgentAction.Power:
                aim = Facing;
                Start(BattleAction.Charge, chargeTicks);
                return false;
            case AgentAction.Dodge:
                previousDodgeRight = !previousDodgeRight;
                Dodge(agentDodge);
                return false;
            case AgentAction.Guard:
                Guard();
                return false;
            case AgentAction.Refill:
                Start(BattleAction.Refill, Ticks(settings.RefillDuration));
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(decision));
            }
        }

        private bool AgentAttack(Point target, float variance, float spread, bool power)
        {
            Spend(power ? 2 : 1);
            Stats.Attacks++;
            lastAttack = Tick;
            float damage = (power ? 22 : 14) * variance;
            int recovery = power ? 7 : 4;
            if ((target - Position).Length <= Reach)
            {
                meleeDamage = damage;
                Start(BattleAction.Melee, recovery);
                return true;
            }

            Point heading = (aim + aim.Side * spread).Unit(aim);
            Shots.Add(new Shot { Position = Position + heading * 0.48f, Direction = heading,
                                 Element = Element, Speed = BoltStep(settings.ChargeTime), Damage = damage,
                                 Radius = Element == BattleElement.Lightning ? 0.14f : 0.22f });
            Start(BattleAction.Attack, recovery);
            return false;
        }

        private void Dodge(Point direction)
        {
            dodgeOrigin = Position;
            Spend(DodgeCost(settings));
            dodgeCooldown = 16 + settings.GetStep(5);
            int steps = DodgeTicks(settings.DodgeDistance);
            dodgeStep = direction * (settings.DodgeDistance / steps);
            Move(dodgeStep);
            Start(BattleAction.Dodge, steps);
        }

        private void Guard()
        {
            int ticks = Ticks(settings.GuardDuration);
            guardCooldown = ticks + 6;
            Start(BattleAction.Guard, ticks);
        }

        private void RefillAmmo()
        {
            int prior = Ammo;
            Ammo = Math.Min(MaxAmmo, Ammo + Refill(settings.RefillDuration));
            trainer?.Earn(Tick, 20, Ammo - prior);
            if (Ammo == MaxAmmo)
                trainer?.Earn(Tick, 22);
        }

        public bool Advance(Point target, float threat, float variance, float spread, float fatigue,
                            Fighter attacker = null, Decision decision = null, Point agentDodge = default)
        {
            guardCooldown = Math.Max(0, guardCooldown - 1);
            dodgeCooldown = Math.Max(0, dodgeCooldown - 1);
            iceTicks = Math.Max(0, iceTicks - 1);
            remaining = Math.Max(0, remaining - 1);
            Point difference = target - Position;
            float distance = difference.Length;
            Facing = difference.Unit(Facing);
            if (usesAgent)
                return AdvanceAgent(target, decision, agentDodge, variance, spread);
            if (enemyMove != null && Action == BattleAction.Ability)
            {
                if (remaining == 0)
                    AdvanceAbility(target, variance, fatigue);
                return false;
            }

            BattleAction? defense =
                Defense(settings, Action, threat, remaining, Ammo, guardCooldown, dodgeCooldown);
            if (defense == BattleAction.Dodge)
            {
                Point sideways = Facing.Side * (dodgeSide ? -1 : 1);
                dodgeSide = !dodgeSide;
                Point intended = Position + sideways * settings.DodgeDistance;
                if (Math.Abs(intended.X) > ArenaLimit || Math.Abs(intended.Z) > ArenaLimit)
                    sideways = sideways * -1;
                if (attacker?.enemyMove != null)
                    sideways = attacker.DodgeDirection(Position, Facing, sideways, settings.DodgeDistance);
                previousAction = AgentAction.Dodge;
                Dodge(sideways);
                return false;
            }
            if (defense == BattleAction.Guard)
            {
                previousAction = AgentAction.Guard;
                Guard();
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
                float recovered = Math.Min(MaxHp - Hp, Healing(settings.HealDuration));
                Hp += recovered;
                Stats.Healing += recovered;
                break;
            case BattleAction.Refill:
                RefillAmmo();
                break;
            }

            // 連射・回復などの途中では作戦を切り替えず、次の行動を選ぶ時だけ判断する。
            if (training != null || trained)
            {
                int state = RewardTraining.Observe(Hp, Ammo, distance);
                int action = training != null ? training.Choose(state, Stats) : settings.Policy[state];
                RewardTraining.Apply(settings, action);
            }

            if (!learningRules && heals > 0 && Hp <= settings.HealStart && Hp <= MaxHp - 7 && Ammo >= 2)
            {
                heals--;
                Spend(2);
                Start(BattleAction.Heal, Ticks(settings.HealDuration));
            }
            else if (Ammo <= 2)
            {
                previousAction = AgentAction.Refill;
                Start(BattleAction.Refill, Ticks(settings.RefillDuration));
            }
            else if (Math.Abs(distance - settings.PreferredDistance) > 0.48f && approachTicks < 5)
            {
                approachTicks++;
                float speed = model == 2 ? 0.45f : 0.34f;
                float walk = Math.Min(speed, Math.Abs(distance - settings.PreferredDistance));
                bool forward = distance > settings.PreferredDistance;
                previousAction = forward ? AgentAction.Approach : AgentAction.Retreat;
                Point direction = Facing * (forward ? 1 : -1);
                Point previous = Position;
                Move(direction * (iceTicks > 0 ? walk * 0.55f : walk));
                if ((Position - previous).LengthSquared < 0.0025f)
                    StartCharge(target);
                else
                    Start(BattleAction.Move, 1);
            }
            else
                StartCharge(target);
            return false;
        }

        private void StartCharge(Point target)
        {
            approachTicks = 0;
            previousAction = AgentAction.Power;
            aim = Facing;
            if (enemyMove == null)
            {
                Start(BattleAction.Charge, chargeTicks);
                return;
            }

            attackOrigin = Position;
            attackTarget = target;
            attackTick = 0;
            mobilityHit = false;
            warnings.Clear();
            BuildWarnings();
            Start(BattleAction.Ability, enemyMove.Windup);
        }

        public IReadOnlyList<BattleAttack> AttackSnapshot()
        {
            if (warnings.Count == 0 && displayedStrikes.Count == 0)
                return Array.Empty<BattleAttack>();
            var result = new List<BattleAttack>(warnings.Count + displayedStrikes.Count);
            foreach (Strike warning in warnings)
                result.Add(warning.Snapshot(model, BattleAttackPhase.Warning));
            result.AddRange(displayedStrikes);
            return result.AsReadOnly();
        }

        private static Strike Line(Point start, Point end, float radius)
        {
            return new Strike { Shape = BattleAttackShape.Line, From = start, To = end, Radius = radius,
                                Life = 1 };
        }

        private static Strike Cone(Point start, Point direction, float length, float width)
        {
            return new Strike { Shape = BattleAttackShape.Cone, From = start, To = start + direction * length,
                                Radius = width, Life = 1 };
        }

        private static Strike Circle(Point center, float radius)
        {
            return new Strike { Shape = BattleAttackShape.Circle, From = center, To = center, Radius = radius,
                                Life = 1 };
        }

        private static Strike Ring(Point center, float innerRadius, float radius)
        {
            Strike ring = Circle(center, radius);
            ring.Shape = BattleAttackShape.Ring;
            ring.InnerRadius = innerRadius;
            return ring;
        }

        private void BuildWarnings()
        {
            Point end = attackOrigin + aim * 6;
            switch (model)
            {
            case 1:
                warnings.Add(Line(attackOrigin, attackOrigin + aim * 4.11f, 0.58f));
                break;
            case 2:
                warnings.Add(Line(attackOrigin, attackOrigin + aim * LungeDistance(4.2f), 0.48f));
                break;
            case 3:
                warnings.Add(Cone(attackOrigin, aim, 4.8f, 2.1f));
                break;
            case 4:
                warnings.Add(Circle(attackTarget, 1.25f));
                break;
            case 5:
                warnings.Add(Line(attackOrigin, attackOrigin + aim * 10, 0.23f));
                break;
            case 6:
                warnings.Add(Line(attackOrigin, end, 0.13f));
                break;
            case 7:
                warnings.Add(Line(attackOrigin, end, 0.95f));
                break;
            case 8:
                for (int side = -1; side <= 1; side += 2)
                {
                    Point wing = attackOrigin + aim.Side * (side * 1.5f);
                    warnings.Add(Line(wing, wing + aim.Rotate(-side * 0.36f) * 7, 0.17f));
                }
                break;
            case 9:
                warnings.Add(Cone(attackOrigin, aim, 1.85f, 0.85f));
                break;
            case 10:
                warnings.Add(Circle(attackOrigin + aim * 0.55f, 0.38f));
                break;
            case 11:
                for (int side = -1; side <= 1; side += 2)
                    warnings.Add(Claw(side));
                break;
            case 12:
                warnings.Add(Ring(attackOrigin, 0, 4.56f));
                break;
            case 13:
                warnings.Add(Line(attackOrigin - aim * 5, attackOrigin + aim * 5, 0.32f));
                warnings.Add(Line(attackOrigin - aim.Side * 5, attackOrigin + aim.Side * 5, 0.32f));
                break;
            case 14:
                warnings.Add(Circle(attackTarget, 1.2f));
                break;
            case 15:
                warnings.Add(Line(attackOrigin, attackOrigin + aim * 2.3f, 0.35f));
                break;
            case 16:
                warnings.Add(Line(attackOrigin, end, 0.85f));
                break;
            case 17:
                warnings.Add(Circle(attackOrigin + aim * 1.55f, 2.3f));
                break;
            case 18:
                warnings.Add(Cone(attackOrigin, aim, 5.7f, 1.75f));
                break;
            case 19:
                warnings.Add(Circle(attackTarget, 1.5f));
                break;
            case 20:
                warnings.Add(Line(attackOrigin, attackOrigin + aim * LungeDistance(5.8f), 0.72f));
                break;
            case 21:
                warnings.Add(Ring(attackOrigin, 1.6f, 2.65f));
                break;
            case 22:
                warnings.Add(Line(attackOrigin, end, 0.66f));
                break;
            case 23:
                warnings.Add(Circle(attackOrigin, 4.45f));
                break;
            case 24:
                warnings.Add(Line(attackOrigin, attackOrigin + aim.Rotate(0.27f) * 4, 0.4f));
                break;
            case 25:
                for (int direction = 0; direction < 8; direction++)
                    warnings.Add(Line(attackOrigin,
                                      attackOrigin + aim.Rotate(direction * (float)Math.PI / 4) * 3, 0.14f));
                break;
            case 26:
                warnings.Add(Line(attackOrigin + aim * 1.21f, attackOrigin + aim * 5.4f, 0.18f));
                break;
            case 27:
                warnings.Add(Circle(attackTarget, 1.45f));
                break;
            case 28:
                warnings.Add(Circle(attackTarget, 2.05f));
                break;
            case 29:
                warnings.Add(Circle(attackOrigin + aim * 0.7f, 1.1f));
                break;
            case 30:
                warnings.Add(Line(attackOrigin, end, 0.24f));
                break;
            }

            foreach (Strike warning in warnings)
                warning.Damage = enemyMove.Damage;
        }

        private float LungeDistance(float limit) => Math.Min(limit,
                                                             (attackTarget - attackOrigin).Length + 0.3f);

        private Strike Claw(int side)
        {
            return Line(attackOrigin + aim.Side * (side * 1.45f),
                        attackOrigin + aim * 3.3f + aim.Side * (side * 0.52f), 0.32f);
        }

        private void AdvanceAbility(Point target, float variance, float fatigue)
        {
            if (attackTick == 0)
            {
                attackDamage = enemyMove.Damage * variance * fatigue;
                attackWarnings = warnings.ToArray();
                warnings.Clear();
                Spend(2);
                lastAttack = Tick;
            }
            int endTick = ExecuteAbility(target, attackTick);
            if (attackTick++ >= endTick)
            {
                Hidden = false;
                Height = 0;
                warnings.Clear();
                attackWarnings = Array.Empty<Strike>();
                Start(BattleAction.Wait, enemyMove.Recovery);
            }
        }

        private void StrikePreview(int index = 0)
        {
            AddStrike(attackWarnings[index]);
        }

        private void AddStrike(Strike strike, float scale = 1)
        {
            strike.Damage = attackDamage * scale;
            strikes.Add(strike);
        }

        private void Throw(Point origin, Point direction, float speed, float radius, int life,
                           StrikeMotion motion = StrikeMotion.Straight, float scale = 1)
        {
            Strike strike = Line(origin, origin, radius);
            strike.Motion = motion;
            strike.Origin = origin;
            strike.Direction = direction;
            strike.Speed = speed;
            strike.Life = life;
            strike.ExpireOnHit = true;
            AddStrike(strike, scale);
        }

        private void WarnUntilImpact(Strike strike)
        {
            strike.Damage = enemyMove.Damage;
            warnings.Clear();
            warnings.Add(strike);
        }

        private void Dash(float distance, int step, int steps, float radius, bool canHit)
        {
            Point previous = Position;
            Move(attackOrigin + aim * (distance * (step + 1) / steps) - Position);
            Strike trail = Line(previous, Position, radius);
            trail.Harmless = !canHit;
            AddStrike(trail);
        }

        private int ExecuteAbility(Point target, int tick)
        {
            switch (model)
            {
            case 1:
                Point start = attackOrigin + aim * (tick * 1.37f);
                Strike crack = Line(start, start + aim * 1.37f, 0.58f);
                crack.Harmless = mobilityHit;
                AddStrike(crack);
                return 2;
            case 3:
            case 9:
                StrikePreview();
                return 0;
            case 5:
                Strike beam = attackWarnings[0];
                beam.Life = 4;
                beam.PulseInterval = 3;
                AddStrike(beam, 0.72f);
                return 0;
            case 2:
                Height = (float)Math.Sin(Math.PI * (tick + 1) / 3) * 0.85f;
                Dash(LungeDistance(4.2f), tick, 3, 0.48f, !mobilityHit);
                return 2;
            case 4:
                Strike seed = Circle(attackTarget, 1.25f);
                seed.Delay = 9;
                seed.Life = 10;
                AddStrike(seed);
                return 0;
            case 6:
                if (tick % 3 == 0)
                    Throw(Position, (target - Position).Unit(aim), 0.95f, 0.13f, 10);
                return 6;
            case 7:
                Throw(attackOrigin, aim, 0.67f, 0.95f, 11);
                return 0;
            case 8:
                for (int wing = 0; wing < 2; wing++)
                {
                    Strike lane = attackWarnings[wing];
                    Throw(lane.From, (lane.To - lane.From).Unit(aim), 0.86f, 0.17f, 9, scale: 0.78f);
                }
                return 0;
            case 10:
                Throw(attackOrigin + aim * 0.55f, aim, 0.49f, 0.35f, 19, StrikeMotion.Homing);
                return 0;
            case 11:
                if (tick == 0)
                    StrikePreview(0);
                if (tick == 2)
                    StrikePreview(1);
                return 2;
            case 12:
                Strike wave = Ring(attackOrigin, tick * 0.76f, (tick + 1) * 0.76f);
                wave.Harmless = mobilityHit;
                AddStrike(wave);
                return 5;
            case 13:
                StrikePreview(0);
                StrikePreview(1);
                return 0;
            case 14:
                Strike venom = Circle(attackTarget, 1.2f);
                venom.From = attackOrigin;
                venom.Origin = attackOrigin;
                venom.Motion = StrikeMotion.Arc;
                venom.Delay = 6;
                venom.Life = 7;
                AddStrike(venom);
                return 0;
            case 15:
                Throw(attackOrigin, aim, 0.31f, 0.35f, 7, StrikeMotion.Split);
                return 0;
            case 16:
                Throw(attackOrigin, aim, 0.57f, 0.29f, 14, StrikeMotion.Serpentine);
                return 0;
            case 17:
                Move(attackOrigin + aim * (3.1f * (tick + 1) / 6) - Position);
                Strike shell = Circle(Position, 1.35f);
                shell.Harmless = mobilityHit;
                AddStrike(shell);
                return 5;
            case 18:
                if (tick == 0)
                    StrikePreview();
                if (tick == 2)
                    WarnUntilImpact(Cone(attackOrigin, aim, 5.7f, 1.75f));
                if (tick == 5)
                {
                    warnings.Clear();
                    AddStrike(Cone(attackOrigin, aim, 5.7f, 1.75f));
                }
                return 5;
            case 19:
                Strike ink = Circle(attackTarget, 1.5f);
                ink.Life = 13;
                ink.PulseInterval = 4;
                AddStrike(ink, 0.58f);
                return 0;
            case 20:
                Hidden = tick < 2;
                if (tick == 0)
                    WarnUntilImpact(attackWarnings[0]);
                if (tick == 2)
                    warnings.Clear();
                if (tick >= 2)
                    Dash(LungeDistance(5.8f), tick - 2, 3, 0.72f, !mobilityHit);
                return 4;
            case 21:
                for (int side = -1; side <= 1; side += 2)
                    Throw(attackOrigin, aim * side, 0, 0.5f, 16, StrikeMotion.Orbit, 0.76f);
                return 0;
            case 22:
                Throw(attackOrigin, aim, 1.12f, 0.66f, 11);
                return 0;
            case 23:
                Strike magnet = Circle(attackOrigin, 4.45f);
                magnet.Motion = StrikeMotion.Pull;
                magnet.Delay = 6;
                magnet.Life = 7;
                AddStrike(magnet);
                return 0;
            case 24:
                Throw(attackOrigin, aim.Rotate(0.27f), 0.69f, 0.4f, 22, StrikeMotion.Bounce);
                return 0;
            case 25:
                for (int direction = 0; direction < 8; direction++)
                    Throw(attackOrigin, aim.Rotate(direction * (float)Math.PI / 4), 0.75f, 0.14f, 8);
                return 0;
            case 26:
                Move(aim * 0.66f);
                AddStrike(Line(Position + aim * 0.55f, Position + aim * 4.74f, 0.18f));
                return 0;
            case 27:
                Hidden = tick < 4;
                if (tick == 0)
                    WarnUntilImpact(attackWarnings[0]);
                if (tick == 4)
                {
                    Move(attackTarget - Position);
                    warnings.Clear();
                    StrikePreview();
                }
                return 4;
            case 28:
                if (tick == 0)
                    WarnUntilImpact(attackWarnings[0]);
                Height = (float)Math.Sin(Math.PI * (tick + 1) / 7) * 2.1f;
                Move(attackOrigin + (attackTarget - attackOrigin) * ((tick + 1) / 7f) - Position);
                if (tick == 6)
                {
                    warnings.Clear();
                    StrikePreview();
                }
                return 6;
            case 29:
                Strike vortex = Circle(attackOrigin + aim * 0.7f, 1.1f);
                vortex.Motion = StrikeMotion.Vortex;
                vortex.Origin = attackOrigin;
                vortex.Direction = aim;
                vortex.Life = 22;
                vortex.PulseInterval = 5;
                AddStrike(vortex, 0.65f);
                return 0;
            case 30:
                if (tick == 0)
                    StrikePreview();
                if (tick == 1)
                    WarnUntilImpact(ShortHand());
                if (tick == 5)
                {
                    warnings.Clear();
                    AddStrike(ShortHand(), 0.9f);
                }
                return 5;
            default:
                throw new ArgumentOutOfRangeException(nameof(model));
            }
        }

        private Strike ShortHand()
        {
            return Line(attackOrigin, attackOrigin + aim.Rotate(0.37f) * 4.35f, 0.48f);
        }

        private float ResolveStrikes(Fighter target)
        {
            displayedStrikes.Clear();
            float damage = 0;
            int strikeCount = strikes.Count;
            for (int index = strikeCount - 1; index >= 0; index--)
            {
                Strike strike = strikes[index];
                MoveStrike(strike, target);
                bool active = !strike.IsWarning;
                displayedStrikes.Add(
                    strike.Snapshot(model, active ? BattleAttackPhase.Active : BattleAttackPhase.Warning));

                bool highBounce = strike.Motion == StrikeMotion.Bounce && strike.Height > 0.58f;
                bool hit = active && !highBounce && !target.Hidden && strike.Covers(target.Position);
                bool expired = ++strike.Age >= strike.Life ||
                               (strike.Speed > 0 && strike.Motion != StrikeMotion.Bounce &&
                                strike.To.LengthSquared > 72);
                bool pulse = active && (strike.PulseInterval > 0
                                            ? (strike.Age - 1 - strike.Delay) % strike.PulseInterval == 0
                                        : strike.ExpireOnHit ? hit || expired
                                                             : strike.Age == strike.Delay + 1);
                // 移動弾は通過時の回避を覚え、設置技はダメージの出る瞬間だけ数える。
                if (active && !highBounce && (strike.PulseInterval == 0 || pulse) &&
                    target.Action == BattleAction.Dodge && strike.Covers(target.dodgeOrigin))
                    strike.Evaded = true;
                if (pulse && !strike.Harmless)
                {
                    Stats.Attacks++;
                    float scale = damage > 0 ? 0.35f : 1;
                    float dealt = Contact(target, hit, strike.Damage * scale, Element, strike.Evaded);
                    damage += dealt;
                    if (dealt > 0 && (model == 1 || model == 2 || model == 12 || model == 17 || model == 20))
                        mobilityHit = true;
                    strike.Evaded = false;
                }

                if (!expired && !(hit && strike.ExpireOnHit))
                    continue;
                if (strike.Motion == StrikeMotion.Split)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Strike spore = Line(strike.To, strike.To, 0.25f);
                        spore.Motion = StrikeMotion.Straight;
                        spore.Direction = strike.Direction.Rotate(side * 0.52f);
                        spore.Speed = 0.58f;
                        spore.ExpireOnHit = true;
                        spore.Damage = strike.Damage * 0.70f;
                        spore.Life = 8;
                        strikes.Add(spore);
                    }
                strikes.RemoveAt(index);
            }
            return damage;
        }

        private void MoveStrike(Strike strike, Fighter target)
        {
            switch (strike.Motion)
            {
            case StrikeMotion.Still:
                return;
            case StrikeMotion.Arc:
                float time = Math.Min(1, (strike.Age + 1f) / strike.Delay);
                strike.From = strike.Origin + (strike.To - strike.Origin) * time;
                strike.Height = (float)Math.Sin(Math.PI * time) * 1.8f;
                return;
            case StrikeMotion.Pull:
                if (strike.Age < strike.Delay && target.Action != BattleAction.Guard &&
                    strike.Covers(target.Position))
                {
                    Point inward = strike.To - target.Position;
                    target.Move(inward.Unit(new Point(0, 0)) * Math.Min(0.33f, inward.Length));
                }
                if (strike.Age >= strike.Delay)
                    strike.Radius = 2.25f;
                return;
            case StrikeMotion.Orbit:
                strike.Shape = BattleAttackShape.Circle;
                strike.To = strike.Origin + strike.Direction.Rotate(strike.Age * 0.48f) * 2.1f;
                strike.From = strike.To;
                return;
            case StrikeMotion.Vortex:
                strike.To = strike.Origin + strike.Direction * (0.7f + strike.Age * 0.33f) +
                            strike.Direction.Side * ((float)Math.Sin(strike.Age * 0.25f) * 0.55f);
                strike.From = strike.To;
                return;
            }

            strike.From = strike.To;
            if (strike.Motion == StrikeMotion.Homing)
                strike.Direction =
                    (strike.Direction + (target.Position - strike.To).Unit(strike.Direction) * 0.28f)
                        .Unit(strike.Direction);
            strike.To += strike.Direction * strike.Speed;
            if (strike.Motion == StrikeMotion.Serpentine)
                strike.To = strike.Origin + strike.Direction * (strike.Speed * (strike.Age + 1)) +
                            strike.Direction.Side * ((float)Math.Sin((strike.Age + 1) * 0.82f) * 0.92f);
            if (strike.Motion == StrikeMotion.Bounce)
            {
                if (strike.To.Length > ArenaLimit)
                {
                    Point wall = strike.To.Unit(strike.Direction);
                    strike.Direction -= wall * (2 * Point.Dot(strike.Direction, wall));
                    strike.To = strike.From + strike.Direction * strike.Speed;
                }
                strike.Height = (float)Math.Abs(Math.Sin(strike.Age * Math.PI / 4)) * 0.88f;
            }
        }

        private void Start(BattleAction action, int ticks)
        {
            Action = action;
            remaining = ticks;
        }

        private void Move(Point offset)
        {
            Position = ClampToArena(Position + offset);
        }

        private static Point ClampToArena(Point position)
        {
            float length = position.Length;
            return length > ArenaLimit ? position * (ArenaLimit / length) : position;
        }

        private void Spend(int cost)
        {
            Ammo -= cost;
            trainer?.Earn(Tick, 19, cost);
            if (Ammo == 0)
            {
                Stats.EnergyDepletions++;
                trainer?.Earn(Tick, 21);
            }
        }

        private bool Swing(float variance, float fatigue)
        {
            Spend(ChainCost(ChainIndex));
            int delay = ChainDelay(ChainIndex);
            float power = ChainPower;
            burst--;
            Stats.Attacks++;
            lastAttack = Tick;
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
            lastAttack = Tick;
            Point heading = (aim + aim.Side * spread).Unit(aim);
            Shots.Add(new Shot { Position = Position + heading * 0.48f, Direction = heading,
                                 Element = Element, Speed = BoltStep(settings.ChargeTime),
                                 Damage = BoltDamage * variance * fatigue * power *
                                          (Element == BattleElement.Fire ? 1.1f : 1),
                                 Radius = Element == BattleElement.Lightning ? 0.14f : 0.22f });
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
                bool hit = !target.Hidden && Intersects(shot, difference);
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

            if (enemyMove != null)
                damage += ResolveStrikes(target);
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

        private void RewardHit(Fighter target, float damage)
        {
            if (trainer == null)
                return;
            trainer.Earn(Tick, 0);
            if (damage >= 12)
                trainer.Earn(Tick, 1);
            if (++hitStreak >= 2)
                trainer.Earn(Tick, 2);
            float distance = (target.Position - Position).Length;
            if (distance <= Reach)
                trainer.Earn(Tick, 3);
            if (distance >= 4)
                trainer.Earn(Tick, 4);
            if (Tick - lastDodgeSuccess <= 10)
                trainer.Earn(Tick, 14);
            if (Tick - lastGuardSuccess <= 10)
                trainer.Earn(Tick, 15);
            if (target.Charging)
                trainer.Earn(Tick, 16);
            if (target.Action == BattleAction.Refill)
                trainer.Earn(Tick, 17);
            if (Tick > target.lastAttack && Tick - target.lastAttack <= 6)
                trainer.Earn(Tick, 18);
        }

        private float Contact(Fighter target, bool hit, float damage, BattleElement? element, bool evaded)
        {
            target.Stats.IncomingAttacks++;
            if (!hit)
            {
                hitStreak = 0;
                trainer?.Earn(Tick, 5);
                if (evaded)
                {
                    target.Stats.Dodges++;
                    target.lastDodgeSuccess = Tick;
                    target.receivedStreak = 0;
                    target.trainer?.Earn(Tick, 6);
                }
                return 0;
            }

            if (target.Hidden)
                return 0;
            Stats.Hits++;
            if (element == BattleElement.Ice)
                target.iceTicks = model == 7 ? 14 : 7;
            if (target.Action == BattleAction.Guard)
            {
                target.Stats.Blocks++;
                target.lastGuardSuccess = Tick;
                target.receivedStreak = 0;
                target.trainer?.Earn(Tick, 7);
                damage *= element == BattleElement.Lightning ? (model == 22 ? 0.76f : 0.62f)
                                                             : (target.model == 1 ? 0.18f : 0.32f);
            }
            else
            {
                target.trainer?.Earn(Tick, 8);
                if (++target.receivedStreak >= 2)
                    target.trainer?.Earn(Tick, 9);
            }
            RewardHit(target, damage);
            return damage;
        }
    }
}
}
