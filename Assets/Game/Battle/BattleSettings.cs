using System;

namespace Paramon.Battle
{
[Serializable]
public sealed class BattleSettings
{
    public const int ParameterCount = 10;
    public const int StepCount = 10;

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
    public BattleSettings Clone() => (BattleSettings)MemberwiseClone();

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
        for (int index = 0; index < ParameterCount; index++)
            settings.SetStep(index, GetStep(index));
        return settings;
    }
}
}
