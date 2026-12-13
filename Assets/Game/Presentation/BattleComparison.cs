using System;
using Paramon.Battle;

namespace Paramon.Presentation
{
public sealed class BattleComparison
{
    public BattleResult B { get; }
    public BattleResult A { get; }
    public int FirstDifference { get; } = -1;
    public int LastIndex => Math.Max(B.Frames.Count, A.Frames.Count) - 1;
    public float Duration => Math.Max(B.Duration, A.Duration);

    public BattleComparison(BattleResult b, BattleResult a)
    {
        B = b;
        A = a;
        // 片方が決着した後は、同じ時刻の行動を比べられない。
        int common = Math.Min(b.Frames.Count, a.Frames.Count);
        for (int tick = 0; tick < common; tick++)
        {
            if (a.Frames[tick].PlayerAction == b.Frames[tick].PlayerAction)
                continue;
            FirstDifference = tick;
            break;
        }
    }

    public static bool Matches(BattleResult battle, int outcome, float time, float hp, float enemyHp) =>
        (battle.Draw  ? 0
         : battle.Won ? 1
                      : -1) == outcome
        && battle.Duration == time
        && Math.Abs(battle.PlayerHp - hp) < .0001f && Math.Abs(battle.EnemyHp - enemyHp) < .0001f;
}
}
