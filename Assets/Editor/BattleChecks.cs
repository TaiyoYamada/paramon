using System;
using System.Diagnostics;
using System.Reflection;
using System.Linq;
using Paramon.Battle;
using Paramon.Presentation;
using UnityEngine;

internal static class BattleChecks
{
    internal static void Run()
    {
        PlaybackChecks.Run();
        var fields = typeof(BattleSettings)
                         .GetFields(BindingFlags.Public | BindingFlags.Instance)
                         .Where(f => f.FieldType == typeof(float))
                         .ToArray();
        if (fields.Length != 10 || BattleSimulation.Enemies.Count != 30)
            throw new InvalidOperationException("設定は10項目、練習相手は30体です。");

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

        var attack = CheckTraining(20, 1, 1);
        var repeat = CheckTraining(20, 1, 1);
        var evade = CheckTraining(0, 0, 5);
        if (!attack.SamePolicy(repeat) || attack.SamePolicy(evade))
            throw new InvalidOperationException("学習の再現性または報酬による行動差がありません。");
        var winOnly = CheckTraining(30, 0, 0);
        var noWin = CheckTraining(0, 1, 1);
        if (winOnly.SamePolicy(noWin))
            throw new InvalidOperationException("勝ち点の有無で作戦が変わりません。");
        CheckTraining(0, 0, 0, 5);
        CheckTraining(0, 0, 0, 0, 5);
        CheckTraining(0, 0, 0, 0, 0, 5);
        CheckTraining(10, 3, 2, 5, 4, 5);
        var badPolicy = attack.Clone();
        badPolicy.Policy[0] = RewardTraining.ActionCount;
        if (badPolicy.ValidPolicy() || !attack.Trained)
            throw new InvalidOperationException("学習した作戦の複製または検証に失敗しました。");
        badPolicy.Policy = new int[RewardTraining.StateCount - 1];
        if (badPolicy.ValidPolicy() || !JsonUtility.FromJson<BattleSettings>("{}").ValidPolicy())
            throw new InvalidOperationException("作戦の長さまたは旧形式の扱いが不正です。");
        CheckWire(attack, badPolicy);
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

            if ((seed & 1) != 0)
                player.Policy = attack.Policy;
            if ((seed & 2) != 0)
                opponent.Policy = evade.Policy;
            string json = JsonUtility.ToJson(player);
            var restored = JsonUtility.FromJson<BattleSettings>(json);
            if (!player.SamePolicy(restored))
                throw new InvalidOperationException($"seed={seed} 作戦のJSON復元失敗");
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

        CheckEnemyAttacks();
        CheckComparison();

        int speed = 1;
        foreach (int expected in new[] { 2, 3, 1, 2 })
        {
            speed = ParamonGame.NextBattleSpeed(speed);
            if (speed != expected)
                throw new InvalidOperationException("対戦の再生速度が1倍、2倍、3倍の順に切り替わりません。");
        }

        var baseline = BattleSettings.Default();
        // 同じ作戦の2人が同時にため始めても、互いの予告だけで中断を繰り返さない。
        for (int seed = 1; seed <= 32; seed++)
        {
            var duel = BattleSimulation.Run(baseline, baseline.Clone(), seed);
            if (!duel.Draw || duel.PlayerStats.Attacks == 0 || duel.EnemyStats.Attacks == 0 ||
                duel.PlayerStats.Attacks != duel.EnemyStats.Attacks)
                throw new InvalidOperationException($"seed={seed} 同じ作戦の対戦で攻撃が成立しません。");
        }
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

    // The Unity parser must accept the guest's learned policy unchanged, not silently fall back.
    private static void CheckWire(BattleSettings learned, BattleSettings malformed)
    {
        var parser = typeof(ParamonGame).GetMethod("ReadPeer", BindingFlags.NonPublic | BindingFlags.Static);
        BattleSettings Parse(BattleSettings settings)
        {
            string json = @"{""Version"":2,""Name"":""A"",""Outfit"":[1,0,0,0,0,2],""Settings"":" +
                          JsonUtility.ToJson(settings) + "}";
            object profile = parser.Invoke(null, new object[] { json });
            return profile == null ? null
                                   : (BattleSettings)profile.GetType().GetField("Settings").GetValue(profile);
        }
        if (Parse(learned)?.SamePolicy(learned) != true || Parse(malformed) != null ||
            Parse(BattleSettings.Default())?.Trained != false)
            throw new InvalidOperationException("通信プロフィールの作戦を正しく受理・拒否できません。");
        var invalid = learned.Clone();
        invalid.Policy[1] = -1;
        if (Parse(invalid) != null)
            throw new InvalidOperationException("範囲外の作戦を受信しました。");
    }

    private static BattleSettings CheckTraining(int win, int hit, int dodge, int block = 0, int healthy = 0,
                                                int quick = 0)
    {
        var run = new RewardTraining(win, hit, dodge, block, healthy, quick);
        for (int i = 0; i < RewardTraining.Episodes; i++)
        {
            if (run.Completed != i || run.Learned != null || run.Evaluated != 0)
                throw new InvalidOperationException("学習が終わる前に評価を始めています。");
            run.Step();
        }
        if (run.Learned?.Trained != true)
            throw new InvalidOperationException("作戦が学習されていません。");
        var frozen = run.Learned.Clone();
        for (int i = 0; i < RewardTraining.EvaluationCount; i++)
            run.Step();
        if (!run.Done || !run.Learned.SamePolicy(frozen))
            throw new InvalidOperationException("評価の結果が学習に混ざっています。");
        for (int group = 0; group < RewardTraining.Rivals; group++)
        {
            CheckScore(group, BattleSettings.Default(), run.Before[group]);
            CheckScore(group, frozen, run.After[group]);
        }
        return frozen;

        void CheckScore(int group, BattleSettings settings, RewardTraining.Score score)
        {
            int wins = 0, hits = 0, dodges = 0, blocks = 0, healthyWins = 0, quickWins = 0, points = 0;
            for (int round = 0; round < RewardTraining.Rounds; round++)
            {
                int seed = 524287 + (group * RewardTraining.Rounds + round) * 104729;
                var result = BattleSimulation.Run(settings, RewardTraining.Opponent(group), seed);
                if (result.Won)
                    wins++;
                hits += result.PlayerStats.Hits;
                dodges += result.PlayerStats.Dodges;
                blocks += result.PlayerStats.Blocks;
                bool healthyWin = result.Won && result.PlayerHp >= 50;
                bool quickWin = result.Won && result.Duration <= 12;
                if (healthyWin)
                    healthyWins++;
                if (quickWin)
                    quickWins++;
                points += (result.Won ? win : 0) + Math.Min(8, result.PlayerStats.Hits) * hit +
                          Math.Min(4, result.PlayerStats.Dodges) * dodge +
                          Math.Min(4, result.PlayerStats.Blocks) * block + (healthyWin ? healthy : 0) +
                          (quickWin ? quick : 0);
            }
            if (score.Wins != wins || score.Hits != hits || score.Dodges != dodges ||
                score.Blocks != blocks || score.Healthy != healthyWins || score.Quick != quickWins ||
                score.Points != points)
                throw new InvalidOperationException("同条件での学習前後比較と再戦の結果が一致しません。");
        }
    }

    private static void CheckComparison()
    {
        var settings = BattleSettings.Default();
        const int opponent = 1;
        const int seed = 23088;
        var b = BattleSimulation.Run(settings, opponent, seed);
        var same = BattleSimulation.Run(settings.Clone(), opponent, seed);
        if (new BattleComparison(b, same).FirstDifference != -1 ||
            !BattleComparison.Matches(same, -1, b.Duration, b.PlayerHp, b.EnemyHp) ||
            BattleComparison.Matches(same, 1, b.Duration, b.PlayerHp, b.EnemyHp) ||
            BattleComparison.Matches(same, -1, b.Duration + .1f, b.PlayerHp, b.EnemyHp) ||
            BattleComparison.Matches(same, -1, b.Duration, b.PlayerHp + .1f, b.EnemyHp) ||
            BattleComparison.Matches(same, -1, b.Duration, b.PlayerHp, b.EnemyHp + .1f))
            throw new InvalidOperationException("対戦成績の再現判定が不正です。");

        // マシンウルフ戦のチャージを0.6秒から0.4秒に変更。2.1秒で先に弾を撃つ。
        settings.SetStep(1, 1);
        var a = BattleSimulation.Run(settings, opponent, seed);
        var comparison = new BattleComparison(b, a);
        if (!a.Won || !BattleComparison.Matches(a, 1, a.Duration, a.PlayerHp, a.EnemyHp) ||
            comparison.FirstDifference != 21 || b.Frames[21].PlayerAction != BattleAction.Charge ||
            a.Frames[21].PlayerAction != BattleAction.Attack || a.Duration >= b.Duration ||
            comparison.LastIndex != b.Frames.Count - 1 || comparison.Duration != b.Duration ||
            new BattleComparison(a, b).FirstDifference != comparison.FirstDifference)
            throw new InvalidOperationException("最初の行動の違い、または比較できる時間が不正です。");
    }

    private static void CheckEnemyAttacks()
    {
        var player = BattleSettings.Default();
        player.SetStep(0, 9);
        player.SetStep(5, 9);
        for (int enemy = 0; enemy < BattleSimulation.Enemies.Count; enemy++)
        {
            int model = enemy + 1;
            if (BattleSimulation.Enemies[enemy].ModelIndex != model)
                throw new InvalidOperationException($"敵{model}のモデル番号が不正です。");

            var result = BattleSimulation.Run(player, enemy, 12);
            var replay = BattleSimulation.Run(player, enemy, 12);
            if (result.Frames.Count != replay.Frames.Count)
                throw new InvalidOperationException($"敵{model}の再戦で長さが一致しません。");

            for (int tick = 0; tick < result.Frames.Count; tick++)
            {
                var first = result.Frames[tick];
                var repeat = replay.Frames[tick];
                if (first.EnemyHidden != repeat.EnemyHidden || first.EnemyHeight != repeat.EnemyHeight ||
                    first.EnemyAttacks.Count != repeat.EnemyAttacks.Count ||
                    first.Projectiles.Any(shot => !shot.PlayerOwned))
                    throw new InvalidOperationException($"敵{model}の技の表示が不正です。tick={tick}");
                for (int index = 0; index < first.EnemyAttacks.Count; index++)
                {
                    var attack = first.EnemyAttacks[index];
                    if (attack.ModelIndex != model || !attack.Equals(repeat.EnemyAttacks[index]) ||
                        !(attack.Radius > 0 && attack.InnerRadius >= 0 &&
                          attack.InnerRadius <= attack.Radius))
                        throw new InvalidOperationException($"敵{model}の技が再現できません。tick={tick}");
                }
            }

            var firstMove = result.Frames.SkipWhile(frame => frame.EnemyAttacks.Count == 0)
                                .TakeWhile(frame => frame.EnemyAttacks.Count != 0)
                                .ToArray();
            if (firstMove.Length == 0)
                throw new InvalidOperationException($"敵{model}の技の予告がありません。");
            var all = result.Frames.SelectMany(frame => frame.EnemyAttacks).ToArray();
            var warning = firstMove[0].EnemyAttacks.ToArray();
            var active = all.Where(attack => attack.Phase == BattleAttackPhase.Active).ToArray();
            if (warning.Any(attack => attack.Phase != BattleAttackPhase.Warning) || active.Length == 0 ||
                !ShowsSignature(model, result, warning, active))
                throw new InvalidOperationException($"敵{model}の固有技の動きが不正です。");
        }
    }

    private static bool ShowsSignature(int model, BattleResult result, BattleAttack[] warning,
                                       BattleAttack[] active)
    {
        switch (model)
        {
        case 1:
            return active.Any(attack => Length(attack) < Length(warning[0]) * 0.5f);
        case 2:
        case 28:
            return result.Frames.Any(frame => frame.EnemyHeight > (model == 2 ? 0.5f : 1.5f));
        case 3:
            return active.Any(attack => attack.Shape == BattleAttackShape.Cone && attack.Radius > 2);
        case 4:
            return result.Frames.Any(
                frame => frame.EnemyAction != BattleAction.Ability &&
                         frame.EnemyAttacks.Any(attack => attack.Phase == BattleAttackPhase.Warning));
        case 5:
            return active.Any(attack => Length(attack) > 9);
        case 6:
            return result.Frames.Count(frame => frame.EnemyAction == BattleAction.Ability &&
                                                frame.EnemyAttacks.Any(
                                                    attack => attack.Phase == BattleAttackPhase.Active)) > 2;
        case 7:
            return active.Any(attack => attack.Radius > 0.9f && Length(attack) < 0.7f);
        case 8:
        case 11:
            return warning.Length == 2 && warning[0].FromZ != warning[1].FromZ;
        case 9:
            return active.Any(attack => attack.Shape == BattleAttackShape.Cone && Length(attack) < 2);
        case 10:
            return active.Any(attack => attack.Radius == 0.35f && Length(attack) > 0.45f);
        case 15:
            return active.Any(attack => attack.Radius == 0.35f && Length(attack) < 0.32f) &&
                   active.Any(attack => attack.Radius == 0.25f);
        case 16:
            return active.Any(attack => attack.Radius == 0.29f && Length(attack) > 0.75f);
        case 12:
            return active.Any(attack => attack.Shape == BattleAttackShape.Ring && attack.InnerRadius > 3);
        case 13:
            return warning.Length == 2 &&
                   Math.Abs((warning[0].X - warning[0].FromX) * (warning[1].X - warning[1].FromX) +
                            (warning[0].Z - warning[0].FromZ) * (warning[1].Z - warning[1].FromZ)) < 0.01f;
        case 14:
            return result.Frames.SelectMany(frame => frame.EnemyAttacks)
                .Any(attack => attack.Phase == BattleAttackPhase.Warning && attack.Height > 1.5f);
        case 17:
            return active.Any(attack => attack.Shape == BattleAttackShape.Circle && attack.Radius == 1.35f);
        case 18:
        case 30:
            return HasSecondPulse(result);
        case 19:
            return active.GroupBy(attack => (attack.X, attack.Z)).Any(group => group.Count() >= 13);
        case 20:
        case 27:
            return result.Frames.Any(frame => frame.EnemyHidden);
        case 21:
            return warning[0].Shape == BattleAttackShape.Ring &&
                   active.All(attack => attack.Shape == BattleAttackShape.Circle);
        case 22:
            return active.Any(attack => attack.Radius == 0.66f && Length(attack) > 1.1f);
        case 23:
            return warning[0].Radius == 4.45f && active.Any(attack => attack.Radius == 2.25f);
        case 24:
            return active.Any(attack => attack.Height > 0.8f);
        case 25:
            return warning.Length == 8;
        case 26:
            return active.Any(attack => attack.Radius == 0.18f && Length(attack) > 4);
        case 29:
            return active.Any(attack => attack.Shape == BattleAttackShape.Circle && attack.Radius == 1.1f) &&
                   active.Select(attack => attack.X).Distinct().Count() > 2;
        default:
            throw new ArgumentOutOfRangeException(nameof(model));
        }
    }

    private static float Length(BattleAttack attack)
    {
        float x = attack.X - attack.FromX;
        float z = attack.Z - attack.FromZ;
        return (float)Math.Sqrt(x * x + z * z);
    }

    private static bool HasSecondPulse(BattleResult result)
    {
        int first = -1;
        for (int tick = 0; tick < result.Frames.Count; tick++)
        {
            var attacks = result.Frames[tick].EnemyAttacks;
            if (!attacks.Any(attack => attack.Phase == BattleAttackPhase.Active))
                continue;
            if (first >= 0)
                return tick - first == 5;
            first = tick;
        }
        return false;
    }
}
