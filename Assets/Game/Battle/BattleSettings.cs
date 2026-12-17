using System;

namespace Paramon.Battle
{
[Serializable]
public sealed class BattleSettings
{
    public const int ParameterCount = 10;
    public const int StepCount = 10;

    // 未学習の旧プロフィールでは null または空配列。対戦中は参照だけに使う。
    public int[] Policy = Array.Empty<int>();
    public bool Trained => Policy != null && Policy.Length == RewardTraining.StateCount && ValidPolicy();
    public bool ValidPolicy() => Policy == null || Policy.Length == 0 ||
                                 (Policy.Length == RewardTraining.StateCount &&
                                  Array.TrueForAll(Policy, action => action >= 0 &&
                                                                     action < RewardTraining.ActionCount));

    public bool SamePolicy(BattleSettings other)
    {
        if (!Trained || !other.Trained)
            return Trained == other.Trained;
        for (int i = 0; i < Policy.Length; i++)
            if (Policy[i] != other.Policy[i])
                return false;
        return true;
    }

    public float PreferredDistance = 3.4f;
    public float ChargeTime = 0.6f;
    public float BurstShots = 3;
    public float InterruptThreshold = 12;
    public float GuardThreshold = 9;
    public float DodgeDistance = 1.4f;
    public float GuardDuration = 0.5f;
    public float HealStart = 34;
    public float HealDuration = 0.6f;
    public float RefillDuration = 0.7f;

    private static readonly float[] Minimum = { 1.4f, 0.3f, 1, 4, 3, 0.6f, 0.2f, 10, 0.3f, 0.3f };
    private static readonly float[] Increment = { 0.4f, 0.1f, 1, 2, 2, 0.2f, 0.1f, 8, 0.1f, 0.1f };

    public static BattleSettings Default() => new BattleSettings();
    public BattleSettings Clone()
    {
        var copy = (BattleSettings)MemberwiseClone();
        copy.Policy = Policy == null ? Array.Empty<int>() : (int[])Policy.Clone();
        return copy;
    }

    public float GetValue(int index)
    {
        switch (index)
        {
        case 0:
            return PreferredDistance;
        case 1:
            return ChargeTime;
        case 2:
            return BurstShots;
        case 3:
            return InterruptThreshold;
        case 4:
            return GuardThreshold;
        case 5:
            return DodgeDistance;
        case 6:
            return GuardDuration;
        case 7:
            return HealStart;
        case 8:
            return HealDuration;
        case 9:
            return RefillDuration;
        default:
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    public int GetStep(int index)
    {
        float value = GetValue(index);
        if (float.IsNaN(value) || float.IsInfinity(value))
            throw new ArgumentOutOfRangeException(nameof(value));
        float step = (value - Minimum[index]) / Increment[index];
        return (int)Math.Round(Math.Max(0, Math.Min(StepCount - 1, step)), MidpointRounding.AwayFromZero);
    }

    public void SetStep(int index, int step)
    {
        if (step < 0 || step >= StepCount)
            throw new ArgumentOutOfRangeException(nameof(step));
        float value = (float)Math.Round(Minimum[index] + Increment[index] * step, 2);
        switch (index)
        {
        case 0:
            PreferredDistance = value;
            break;
        case 1:
            ChargeTime = value;
            break;
        case 2:
            BurstShots = value;
            break;
        case 3:
            InterruptThreshold = value;
            break;
        case 4:
            GuardThreshold = value;
            break;
        case 5:
            DodgeDistance = value;
            break;
        case 6:
            GuardDuration = value;
            break;
        case 7:
            HealStart = value;
            break;
        case 8:
            HealDuration = value;
            break;
        case 9:
            RefillDuration = value;
            break;
        }
    }

    public BattleElement PlayerElement() => (BattleElement)(GetStep(1) % 3);

    internal BattleSettings Normalized()
    {
        BattleSettings settings = Clone();
        if (!settings.ValidPolicy())
            settings.Policy = Array.Empty<int>();
        for (int index = 0; index < ParameterCount; index++)
            settings.SetStep(index, GetStep(index));
        return settings;
    }
}
}

namespace Paramon.Battle
{
// 学習用の価値表や乱数はローカルだけで持つ。実戦が使うのは選び終えた8個の作戦番号のみ。
public sealed class RewardTraining
{
    public const int StateCount = 8;
    public const int ActionCount = 4;
    public const int Episodes = 96;
    public const int Rounds = 4;
    public const int HitCap = 8, DefenseCap = 4, HealthyHp = 50, QuickSeconds = 12;
    public const int Rivals = 3;
    public const int EvaluationCount = Rounds * Rivals;
    private static readonly int[] Opponents = { 0, 1, 2 };
    public static int Opponent(int group) => Opponents[group];

    // 0: 基本、1: 近くで連射、2: 距離を取って回避、3: ガードと早めの回復。
    // 強さや命中率を直接変えず、従来の行動範囲内で選ぶ。
    internal static void Apply(BattleSettings settings, int action)
    {
        settings.PreferredDistance = action == 1 ? 1.8f : action == 2 ? 4.6f : 3.4f;
        settings.BurstShots = action == 1 ? 5 : action == 2 ? 2 : 3;
        settings.GuardThreshold = action == 1 ? 21 : action == 0 ? 9 : 3;
        settings.InterruptThreshold = action == 1 ? 22 : action == 0 ? 12 : 4;
        settings.DodgeDistance = action == 2 ? 2.2f : 1.4f;
        settings.HealStart = action == 3 ? 66 : 34;
    }

    internal static int Observe(float hp, int ammo, float distance) => (hp <= 45 ? 4 : 0) |
                                                                       (ammo <= 5 ? 2 : 0) |
                                                                       (distance <= 3.4f ? 1 : 0);

    [Serializable]
    public sealed class Score
    {
        public int Wins;
        public int Hits;
        public int Dodges;
        public int Blocks;
        public int Healthy;
        public int Quick;
        public int Points;

        internal void Add(BattleResult result, int points)
        {
            if (result.Won)
                Wins++;
            Hits += result.PlayerStats.Hits;
            Dodges += result.PlayerStats.Dodges;
            Blocks += result.PlayerStats.Blocks;
            if (HealthyWin(result))
                Healthy++;
            if (QuickWin(result))
                Quick++;
            Points += points;
        }
    }

    private readonly float[,] values = new float[StateCount, ActionCount];
    private readonly int[,] visits = new int[StateCount, ActionCount];
    private readonly int[] choices = new int[BattleSimulation.MaxTicks];
    private readonly int[] pointsAtChoice = new int[BattleSimulation.MaxTicks];
    private int count;
    private uint random = 0x42567893u;
    public int Win { get; }
    public int Hit { get; }
    public int Dodge { get; }
    public int Block { get; }
    public int Healthy { get; }
    public int Quick { get; }
    public int Completed { get; private set; }
    public int LastPoints { get; private set; }
    public int Evaluated { get; private set; }
    public bool Done => Evaluated == EvaluationCount;
    public BattleSettings Learned { get; private set; }
    public Score[] Before { get; } = { new Score(), new Score(), new Score() };
    public Score[] After { get; } = { new Score(), new Score(), new Score() };

    public RewardTraining(int win, int hit, int dodge, int block = 0, int healthy = 0, int quick = 0)
    {
        if (win < 0 || win > 30 || hit < 0 || hit > 5 || dodge < 0 || dodge > 5 || block < 0 || block > 5 ||
            healthy < 0 || healthy > 5 || quick < 0 || quick > 5 ||
            win + hit + dodge + block + healthy + quick == 0)
            throw new ArgumentOutOfRangeException(nameof(win));
        Win = win;
        Hit = hit;
        Dodge = dodge;
        Block = block;
        Healthy = healthy;
        Quick = quick;
    }

    private int Best(int state)
    {
        int best = 0;
        for (int i = 1; i < ActionCount; i++)
            if (values[state, i] > values[state, best])
                best = i;
        return best;
    }

    private int Next(int range)
    {
        random = unchecked(random * 1664525u + 1013904223u);
        return (int)(((ulong)random * (uint)range) >> 32);
    }

    // Cap event bonuses by battle so repeated low-value contacts cannot score without limit.
    private int Points(BattleStats stats) =>
        Hit * Math.Min(stats.Hits, HitCap) + Dodge * Math.Min(stats.Dodges, DefenseCap) +
        Block * Math.Min(stats.Blocks, DefenseCap);
    private static bool HealthyWin(BattleResult result) => result.Won && result.PlayerHp >= HealthyHp;
    private static bool QuickWin(BattleResult result) => result.Won && result.Duration <= QuickSeconds;
    private int Reward(BattleResult result) => Points(result.PlayerStats) + (result.Won ? Win : 0) +
                                               (HealthyWin(result) ? Healthy : 0) +
                                               (QuickWin(result) ? Quick : 0);

    internal int Choose(int state, BattleStats stats)
    {
        // ε-greedy。戦闘の乱数とは別系列。試す割合を序盤の65%から終盤の約10%に下げる。
        int action = Next(100) < 65 - 55 * Completed / Episodes ? Next(ActionCount) : Best(state);
        choices[count] = state * ActionCount + action;
        pointsAtChoice[count++] = Points(stats);
        return action;
    }

    private void Train()
    {
        count = 0;
        int rival = Opponents[Completed % (Rivals - 1)];
        var result = BattleSimulation.Practice(rival, 77113 + 31337 * Completed, this);
        LastPoints = Reward(result);
        // 毎訪問モンテカルロ法。選択より前に得ていた分を除き、終局までの報酬を平均する。
        for (int i = 0; i < count; i++)
        {
            int state = choices[i] / ActionCount, action = choices[i] % ActionCount;
            int sample = LastPoints - pointsAtChoice[i];
            values[state, action] += (sample - values[state, action]) / ++visits[state, action];
        }
        if (++Completed != Episodes)
            return;
        Learned = BattleSettings.Default();
        Learned.Policy = new int[StateCount];
        for (int state = 0; state < StateCount; state++)
            Learned.Policy[state] = Best(state);
    }

    // 1回の呼び出しで練習1戦か比較1組。評価結果は学習に戻さない。
    public void Step()
    {
        if (Done)
            return;
        if (Completed < Episodes)
        {
            Train();
            return;
        }
        int group = Evaluated / Rounds;
        int seed = 524287 + Evaluated * 104729;
        int enemy = Opponents[group];
        var before = BattleSimulation.Run(BattleSettings.Default(), enemy, seed);
        var after = BattleSimulation.Run(Learned, enemy, seed);
        Before[group].Add(before, Reward(before));
        After[group].Add(after, Reward(after));
        Evaluated++;
    }
}
}
