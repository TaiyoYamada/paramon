using System;
using System.Globalization;
using Paramon.Battle;

internal static class BattleCli
{
    public static void Main(string[] arguments)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (arguments.Length == 1 && arguments[0] == "--rules")
        {
            Console.WriteLine($"{BattleSimulation.RulesVersion},{BattleSimulation.Enemies.Count}");
            return;
        }
        Console.WriteLine(
            "id,seed,enemy,won,draw,duration,player_hp,enemy_hp,attacks,hit_rate,dodge_rate,healing,energy_depletions," +
            "enemy_attacks,enemy_hit_rate,enemy_dodge_rate,enemy_healing,enemy_energy_depletions,timeout,trace,reverse_trace");
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            string[] columns = line.Split(',');
            int seed = int.Parse(columns[1]);
            int enemy = int.Parse(columns[2]);
            BattleSettings settings = ReadSettings(columns, 3);
            BattleResult result = enemy >= 0
                                      ? BattleSimulation.Run(settings, enemy, seed)
                                      : BattleSimulation.Run(settings, ReadSettings(columns, 13), seed);
            BattleStats stats = result.PlayerStats;
            BattleStats opponent = result.EnemyStats;
            Console.WriteLine(
                string.Join(",", new object[] { columns[0],
                                                seed,
                                                enemy,
                                                result.Won ? 1 : 0,
                                                result.Draw ? 1 : 0,
                                                result.Duration,
                                                result.PlayerHp,
                                                result.EnemyHp,
                                                stats.Attacks,
                                                stats.HitRate,
                                                stats.DodgeRate,
                                                stats.Healing,
                                                stats.EnergyDepletions,
                                                opponent.Attacks,
                                                opponent.HitRate,
                                                opponent.DodgeRate,
                                                opponent.Healing,
                                                opponent.EnergyDepletions,
                                                result.Duration >= BattleSimulation.MaxTicks / 10f ? 1 : 0,
                                                Trace(result, false),
                                                Trace(result, true) }));
        }
    }

    private static uint Trace(BattleResult result, bool reverse)
    {
        uint hash = 2166136261;
        foreach (BattleFrame frame in result.Frames)
        {
            hash = Mix(hash, reverse ? frame.EnemyHp : frame.PlayerHp);
            hash = Mix(hash, reverse ? frame.PlayerHp : frame.EnemyHp);
            hash = Mix(hash, reverse ? frame.EnemyAmmo : frame.Ammo);
            hash = Mix(hash, reverse ? frame.Ammo : frame.EnemyAmmo);
            hash = Mix(hash, (int)(reverse ? frame.EnemyAction : frame.PlayerAction));
            hash = Mix(hash, (int)(reverse ? frame.PlayerAction : frame.EnemyAction));
            int sign = reverse ? -1 : 1;
            hash = Mix(hash, sign * (reverse ? frame.EnemyX : frame.PlayerX));
            hash = Mix(hash, sign * (reverse ? frame.EnemyZ : frame.PlayerZ));
            hash = Mix(hash, sign * (reverse ? frame.PlayerX : frame.EnemyX));
            hash = Mix(hash, sign * (reverse ? frame.PlayerZ : frame.EnemyZ));
        }
        return hash;
    }

    private static uint Mix(uint hash,
                            float value) => unchecked((hash ^ (uint)(int)(value * 10000)) * 16777619);

    private static BattleSettings ReadSettings(string[] columns, int start)
    {
        var settings = BattleSettings.Default();
        for (int index = 0; index < BattleSettings.ParameterCount; index++)
            settings.SetStep(index, int.Parse(columns[start + index]));
        return settings;
    }
}
