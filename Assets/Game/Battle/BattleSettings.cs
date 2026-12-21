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
    public float[] Weights = Array.Empty<float>();
    public bool HasBrain => Dqn.ValidWeights(Weights);
    public bool Trained =>
        Policy != null && Policy.Length == RewardTraining.StateCount && ValidLegacyPolicy();
    public bool ValidPolicy() => ValidLegacyPolicy() && (Weights == null || Weights.Length == 0 || HasBrain);
    private bool ValidLegacyPolicy() =>
        Policy == null || Policy.Length == 0 ||
        (Policy.Length == RewardTraining.StateCount &&
         Array.TrueForAll(Policy, action => action >= 0 && action < RewardTraining.ActionCount));

    public bool SamePolicy(BattleSettings other)
    {
        if (HasBrain || other.HasBrain)
        {
            if (!HasBrain || !other.HasBrain)
                return false;
            for (int i = 0; i < Weights.Length; i++)
                if (Weights[i] != other.Weights[i])
                    return false;
            return true;
        }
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
        copy.Weights = Weights == null ? Array.Empty<float>() : (float[])Weights.Clone();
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
        if (!settings.ValidLegacyPolicy())
            settings.Policy = Array.Empty<int>();
        if (!settings.HasBrain)
            settings.Weights = Array.Empty<float>();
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
    public const int HitCap = 8, DefenseCap = 4, HealthyHp = 50, QuickSeconds = 12;
    private const int Pairs = StateCount * ActionCount;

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
    public sealed class Memory
    {
        public long[] Totals = new long[Pairs];
        public int[] Visits = new int[Pairs];
        public int[] ByEnemy = new int[BattleSimulation.Enemies.Count];
        public int Completed;

        public bool Valid() =>
            Totals?.Length == Pairs && Visits?.Length == Pairs
            && ByEnemy?.Length == BattleSimulation.Enemies.Count
            && Completed > 0 && Array.TrueForAll(Totals, n => n >= 0) &&
            Array.TrueForAll(Visits, n => n >= 0) && Array.TrueForAll(ByEnemy, n => n >= 0);

        internal Memory Copy() => new Memory { Totals = (long[])Totals.Clone(),
                                               Visits = (int[])Visits.Clone(),
                                               ByEnemy = (int[])ByEnemy.Clone(), Completed = Completed };
    }

    public sealed class Episode
    {
        private readonly RewardTraining trainer;
        private readonly int rival;
        private readonly Memory memory;
        private readonly int[] choices = new int[BattleSimulation.MaxTicks];
        private readonly int[] pointsAtChoice = new int[BattleSimulation.MaxTicks];
        private uint random;
        private int count;
        private bool consumed;

        internal Episode(RewardTraining trainer, int rival, int seed, Memory memory)
        {
            this.trainer = trainer;
            this.rival = rival;
            this.memory = memory;
            random = unchecked((uint)seed * 0x9E3779B9u + (uint)memory.Completed * 31337u + 0x42567893u);
        }

        public BattleResult Battle { get; internal set; }
        public int Rival => rival;

        private int Next(int range)
        {
            random = unchecked(random * 1664525u + 1013904223u);
            return (int)(((ulong)random * (uint)range) >> 32);
        }

        internal int Choose(int state, BattleStats stats)
        {
            int rate = 65 - Math.Min(55, 5 * Math.Min(11, memory.Completed));
            int action = Next(100) < rate ? Next(ActionCount) : Best(memory, state);
            choices[count] = state * ActionCount + action;
            pointsAtChoice[count++] = trainer.Points(stats);
            return action;
        }

        // 結果の再表示や途中離脱では、値表も作戦も更新しない。
        public Memory Complete(BattleResult shown, float elapsed)
        {
            if (consumed || shown == null || !ReferenceEquals(shown, Battle) || !(elapsed >= Battle.Duration))
                return null;
            consumed = true;
            int reward = trainer.Reward(Battle);
            var next = memory.Copy();
            for (int i = 0; i < count; i++)
            {
                int pair = choices[i];
                next.Totals[pair] += reward - pointsAtChoice[i];
                next.Visits[pair]++;
            }
            next.ByEnemy[rival]++;
            next.Completed++;
            return next;
        }
    }

    public int Win { get; }
    public int Hit { get; }
    public int Dodge { get; }
    public int Block { get; }
    public int Healthy { get; }
    public int Quick { get; }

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

    private static int Best(Memory memory, int state)
    {
        int best = 0;
        double score = 0;
        for (int i = 0; i < ActionCount; i++)
        {
            int pair = state * ActionCount + i;
            double mean = memory.Visits[pair] == 0 ? 0 : (double)memory.Totals[pair] / memory.Visits[pair];
            if (mean > score)
            {
                best = i;
                score = mean;
            }
        }
        return best;
    }

    public static BattleSettings Policy(Memory memory)
    {
        var settings = BattleSettings.Default();
        if (memory?.Valid() != true)
            return settings;
        settings.Policy = new int[StateCount];
        for (int state = 0; state < StateCount; state++)
            settings.Policy[state] = Best(memory, state);
        return settings;
    }

    // 回数の上限はバトル単位。ポイントがつく回数を結果にも表示する。
    private int Points(BattleStats stats) =>
        Hit * Math.Min(stats.Hits, HitCap) + Dodge * Math.Min(stats.Dodges, DefenseCap) +
        Block * Math.Min(stats.Blocks, DefenseCap);

    public int[] Counts(BattleResult result) => new[] { result.Won ? 1 : 0,
                                                        Math.Min(result.PlayerStats.Hits, HitCap),
                                                        Math.Min(result.PlayerStats.Dodges, DefenseCap),
                                                        Math.Min(result.PlayerStats.Blocks, DefenseCap),
                                                        result.Won && result.PlayerHp >= HealthyHp ? 1 : 0,
                                                        result.Won && result.Duration <= QuickSeconds ? 1
                                                                                                      : 0 };

    public int Reward(BattleResult result) => Points(result.PlayerStats) + (result.Won ? Win : 0) +
                                              (result.Won && result.PlayerHp >= HealthyHp ? Healthy : 0) +
                                              (result.Won && result.Duration <= QuickSeconds ? Quick : 0);

    public Episode Begin(int enemy, int seed, Memory prior = null)
    {
        var episode = new Episode(this, enemy, seed, prior?.Valid() == true ? prior.Copy() : new Memory());
        episode.Battle = BattleSimulation.Practice(enemy, seed, episode);
        return episode;
    }
}
}
