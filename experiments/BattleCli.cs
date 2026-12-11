using System;
using System.Globalization;
using System.Linq;
using Paramon.Battle;

internal static class BattleCli
{
    public static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Console.WriteLine("id,seed,enemy,won,draw,duration,player_hp,enemy_hp,attack_ticks,guard_ticks," +
                          "dodge_ticks,heal_ticks,refill_ticks,wait_ticks,timeout,trace");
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
            int[] ticks = new int[7];
            uint trace = 2166136261;
            foreach (BattleFrame frame in result.Frames.Skip(1))
            {
                ticks[(int)frame.PlayerAction]++;
                trace = unchecked((trace ^ (uint)(frame.PlayerHp * 1000)) * 16777619);
                trace = unchecked((trace ^ (uint)(frame.EnemyHp * 1000)) * 16777619);
                trace = unchecked((trace ^ (uint)((int)frame.PlayerAction + 7 * (int)frame.EnemyAction)) *
                                  16777619);
            }
            Console.WriteLine(string.Join(
                ",", new object[] { columns[0], seed, enemy, result.Won ? 1 : 0, result.Draw ? 1 : 0,
                                    result.Duration, result.PlayerHp, result.EnemyHp,
                                    ticks[(int)BattleAction.Attack] + ticks[(int)BattleAction.Charge],
                                    ticks[(int)BattleAction.Guard], ticks[(int)BattleAction.Dodge],
                                    ticks[(int)BattleAction.Heal], ticks[(int)BattleAction.Refill],
                                    ticks[(int)BattleAction.Wait],
                                    result.Duration >= BattleSimulation.MaxTicks / 10f ? 1 : 0, trace }));
        }
    }

    private static BattleSettings ReadSettings(string[] columns, int start)
    {
        float[] values = columns.Skip(start).Take(10).Select(float.Parse).ToArray();
        return new BattleSettings { ChargeTime = values[0],         BurstShots = values[1],
                                    InterruptThreshold = values[2], GuardThreshold = values[3],
                                    DodgeThreshold = values[4],     GuardDuration = values[5],
                                    HealStart = values[6],          HealEnd = values[7],
                                    RefillStart = values[8],        RefillEnd = values[9] };
    }
}
