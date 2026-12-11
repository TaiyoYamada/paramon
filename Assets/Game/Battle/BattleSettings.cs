using System;

namespace Paramon.Battle
{
    [Serializable]
    public sealed class BattleSettings
    {
        public float ChargeTime = 0.7f;
        public float BurstShots = 3;
        public float InterruptThreshold = 0.68f;
        public float GuardThreshold = 0.38f;
        public float DodgeThreshold = 0.8f;
        public float GuardDuration = 0.5f;
        public float HealStart = 0.36f;
        public float HealEnd = 0.61f;
        public float RefillStart = 0.24f;
        public float RefillEnd = 0.84f;

        public static BattleSettings Default() => new BattleSettings();

        public BattleSettings Clone() => (BattleSettings)MemberwiseClone();

        internal BattleSettings Normalized()
        {
            BattleSettings copy = Clone();
            copy.ChargeTime = Limit(ChargeTime, 0.2f, 1.5f);
            copy.BurstShots = (float)Math.Round(Limit(BurstShots, 1, 5), MidpointRounding.AwayFromZero);
            copy.InterruptThreshold = Limit(InterruptThreshold, 0, 1);
            copy.GuardThreshold = Limit(GuardThreshold, 0, 1);
            copy.DodgeThreshold = Limit(DodgeThreshold, 0, 1);
            copy.GuardDuration = Limit(GuardDuration, 0.2f, 1.2f);
            copy.HealStart = Limit(HealStart, 0, 1);
            copy.HealEnd = Limit(HealEnd, copy.HealStart, 1);
            copy.RefillStart = Limit(RefillStart, 0, 1);
            copy.RefillEnd = Limit(RefillEnd, copy.RefillStart, 1);
            return copy;
        }

        private static float Limit(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
