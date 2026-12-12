using System;
using System.Diagnostics;
using System.Reflection;
using Paramon.Battle;
using UnityEngine;

internal static class BattleChecks
{
    internal static void Run()
    {
        var fields = typeof(BattleSettings).GetFields(BindingFlags.Public | BindingFlags.Instance);
        if (fields.Length != 10 || BattleSimulation.Enemies.Count != 50)
            throw new InvalidOperationException("設定は10項目、練習相手は50体です。");

        foreach (var field in fields)
        {
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                var settings = BattleSettings.Default();
                field.SetValue(settings, invalid);
                try
                {
                    BattleSimulation.Run(settings, 0);
                }
                catch (ArgumentOutOfRangeException)
                {
                    continue;
                }
                throw new InvalidOperationException($"{field.Name} に {invalid} が使えました。");
            }
        }

        const int cases = 512;
        for (int seed = -cases / 2; seed < cases / 2; seed++)
        {
            var random = new System.Random(seed + cases);
            var player = BattleSettings.Default();
            var opponent = BattleSettings.Default();
            for (int index = 0; index < BattleSettings.ParameterCount; index++)
            {
                player.SetStep(index, random.Next(BattleSettings.StepCount));
                opponent.SetStep(index, random.Next(BattleSettings.StepCount));
            }
            if (seed % 16 == 0)
                foreach (var field in fields)
                {
                    // 範囲外や刻みの途中、連射数の端数も含める。
                    const float scale = 10;
                    field.SetValue(player, scale * random.Next(-50, 201) / 100f);
                    field.SetValue(opponent, scale * random.Next(-50, 201) / 100f);
                }

            string json = JsonUtility.ToJson(player);
            var restored = JsonUtility.FromJson<BattleSettings>(json);
            foreach (var field in fields)
                if (!field.GetValue(player).Equals(field.GetValue(restored)))
                    throw new InvalidOperationException($"seed={seed} JSON復元失敗 {field.Name}");

            var result = BattleSimulation.Run(player, opponent, seed);
            var replay = BattleSimulation.Run(restored, opponent, seed);
            var reverse = BattleSimulation.Run(opponent, player, seed);
            int last = result.Frames.Count - 1;
            if (last <= 0 || last > BattleSimulation.MaxTicks || last + 1 != replay.Frames.Count ||
                last + 1 != reverse.Frames.Count ||
                (last < BattleSimulation.MaxTicks && result.PlayerHp > 0 && result.EnemyHp > 0))
                throw new InvalidOperationException($"seed={seed} 戦闘の終了時刻が不正です。");

            if (result.Draw != reverse.Draw ||
                (result.Draw ? result.Won || reverse.Won : result.Won == reverse.Won))
                throw new InvalidOperationException($"seed={seed} 先後の勝敗が一致しません。");

            for (int tick = 0; tick <= last; tick++)
            {
                var frame = result.Frames[tick];
                var copy = replay.Frames[tick];
                var mirror = reverse.Frames[tick];
                if (!frame.Time.Equals((float)(tick / 10.0)) ||
                    !(frame.PlayerHp >= 0 && frame.PlayerHp <= BattleSimulation.MaxHp) ||
                    !(frame.EnemyHp >= 0 && frame.EnemyHp <= BattleSimulation.MaxHp) || frame.Ammo < 0 ||
                    frame.Ammo > BattleSimulation.MaxAmmo || frame.EnemyAmmo < 0 ||
                    frame.EnemyAmmo > BattleSimulation.MaxAmmo ||
                    (tick < last && (frame.PlayerHp == 0 || frame.EnemyHp == 0)))
                    throw new InvalidOperationException(
                        $"seed={seed} tick={tick} time={frame.Time:R} hp={frame.PlayerHp:R},{frame.EnemyHp:R} energy={frame.Ammo},{frame.EnemyAmmo} last={last}");

                if (frame.Time != copy.Time || frame.PlayerHp != copy.PlayerHp ||
                    frame.EnemyHp != copy.EnemyHp || frame.Ammo != copy.Ammo ||
                    frame.EnemyAmmo != copy.EnemyAmmo || frame.PlayerAction != copy.PlayerAction ||
                    frame.EnemyAction != copy.EnemyAction || frame.PlayerHit != copy.PlayerHit ||
                    frame.EnemyHit != copy.EnemyHit || frame.Event != copy.Event ||
                    frame.PlayerX != copy.PlayerX || frame.PlayerZ != copy.PlayerZ ||
                    frame.EnemyX != copy.EnemyX || frame.EnemyZ != copy.EnemyZ)
                    throw new InvalidOperationException(
                        $"seed={seed} tick={tick} 再戦の経過が一致しません。");

                if (frame.Time != mirror.Time || frame.PlayerHp != mirror.EnemyHp ||
                    frame.EnemyHp != mirror.PlayerHp || frame.Ammo != mirror.EnemyAmmo ||
                    frame.EnemyAmmo != mirror.Ammo || frame.PlayerAction != mirror.EnemyAction ||
                    frame.EnemyAction != mirror.PlayerAction || frame.PlayerHit != mirror.EnemyHit ||
                    frame.EnemyHit != mirror.PlayerHit || frame.PlayerX != -mirror.EnemyX ||
                    frame.PlayerZ != -mirror.EnemyZ || frame.EnemyX != -mirror.PlayerX ||
                    frame.EnemyZ != -mirror.PlayerZ)
                    throw new InvalidOperationException(
                        $"seed={seed} tick={tick} 先後の経過が一致しません。");
                if (frame.Projectiles.Count != copy.Projectiles.Count ||
                    frame.Projectiles.Count != mirror.Projectiles.Count)
                    throw new InvalidOperationException($"seed={seed} tick={tick} 弾の数が一致しません。");
                int mirrorPlayerCount = 0;
                while (mirrorPlayerCount < mirror.Projectiles.Count &&
                       mirror.Projectiles[mirrorPlayerCount].PlayerOwned)
                    mirrorPlayerCount++;
                int nextPlayerShot = mirrorPlayerCount;
                int nextEnemyShot = 0;
                for (int shot = 0; shot < frame.Projectiles.Count; shot++)
                {
                    var original = frame.Projectiles[shot];
                    var repeated = copy.Projectiles[shot];
                    if (original.X == original.FromX && original.Z == original.FromZ)
                        throw new InvalidOperationException($"seed={seed} tick={tick} 弾が静止しています。");
                    if (original.FromX != repeated.FromX || original.FromZ != repeated.FromZ ||
                        original.X != repeated.X || original.Z != repeated.Z ||
                        original.Element != repeated.Element || original.PlayerOwned != repeated.PlayerOwned)
                        throw new InvalidOperationException(
                            $"seed={seed} tick={tick} 弾の経過が一致しません。");
                    var swapped =
                        mirror.Projectiles[original.PlayerOwned ? nextPlayerShot++ : nextEnemyShot++];
                    if (original.FromX != -swapped.FromX || original.FromZ != -swapped.FromZ ||
                        original.X != -swapped.X || original.Z != -swapped.Z ||
                        original.Element != swapped.Element || original.PlayerOwned == swapped.PlayerOwned)
                        throw new InvalidOperationException(
                            $"seed={seed} tick={tick} 先後で弾の経過が一致しません。");
                }
            }

            var stats = result.PlayerStats;
            var other = reverse.EnemyStats;
            if (stats.Hits > stats.Attacks || stats.Dodges > stats.IncomingAttacks ||
                stats.Attacks != other.Attacks || stats.Hits != other.Hits || stats.Dodges != other.Dodges ||
                stats.IncomingAttacks != other.IncomingAttacks || stats.Healing != other.Healing ||
                stats.EnergyDepletions != other.EnergyDepletions)
                throw new InvalidOperationException($"seed={seed} 戦績の集計が一致しません。");
        }

        var baseline = BattleSettings.Default();
        const int matches = 500;
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < matches; i++)
            BattleSimulation.Run(baseline, i % BattleSimulation.Enemies.Count, i);
        timer.Stop();
        double average = timer.Elapsed.TotalMilliseconds / matches;
        UnityEngine.Debug.Log($"戦闘検証 {cases} 組、既定設定 {matches} 戦の平均計算時間 {average:F3} ms");
        if (average > 1000.0 / 60)
            throw new InvalidOperationException("1戦の平均計算時間が60fpsの1フレームを超えました。");
    }
}
