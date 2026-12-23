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

        var (attack, evade) = CheckVisibleTraining();
        var badPolicy = attack.Clone();
        badPolicy.Policy[0] = RewardTraining.ActionCount;
        if (badPolicy.ValidPolicy() || !attack.Trained)
            throw new InvalidOperationException("学習した作戦の複製または検証に失敗しました。");
        badPolicy.Policy = new int[RewardTraining.StateCount - 1];
        if (badPolicy.ValidPolicy() || !JsonUtility.FromJson<BattleSettings>("{}").ValidPolicy())
            throw new InvalidOperationException("作戦の長さまたは旧形式の扱いが不正です。");
        CheckWire(CheckDqn());
        CheckDqnBattles();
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

    private static BattleSettings CheckDqn()
    {
        var rewards = new int[Dqn.RewardCount];
        rewards[(int)RewardEvent.Attack] = 3;
        rewards[(int)RewardEvent.Health] = -2;
        var initial = new float[Dqn.WeightCount];
        var trainer = new Dqn(31, rewards, initial);
        var repeat = new Dqn(31, rewards, initial);
        var state = new float[Dqn.InputCount];
        const int episodes = 32;
        int mask = 1 << (int)AgentAction.Attack;
        for (int episode = 0; episode < episodes; episode++)
        {
            foreach (var run in new[] { trainer, repeat })
            {
                run.Begin(episode, episodes);
                var decision = run.Choose(0, state, mask);
                if (decision.Action != AgentAction.Attack || decision.Mask != mask || decision.Tick != 0)
                    throw new InvalidOperationException("選べない行動を学習で選びました。");
                run.Earn(1, RewardEvent.Attack, 1.5f);
                run.Earn(1, RewardEvent.Block);
                run.Earn(2, RewardEvent.Health);
                run.Finish(3);
                if (run.RewardEvents.Count != 2 || run.RewardEvents[0] != (1, RewardEvent.Attack, 4.5f) ||
                    run.RewardEvents[1] != (2, RewardEvent.Health, -2f))
                    throw new InvalidOperationException("表示する報酬の時刻、種類、点数が一致しません。");
                if (run.Score != 2.5f)
                    throw new InvalidOperationException("報酬の内訳と合計が一致しません。");
            }
        }

        var chosen = Dqn.Evaluate(trainer.Weights, 5, state, mask);
        if (chosen.Q[(int)AgentAction.Attack] <= 0 || initial.Any(value => value != 0) ||
            !trainer.Weights.SequenceEqual(repeat.Weights))
            throw new InvalidOperationException("重みの更新、複製、再現性の確認に失敗しました。");
        int[] personality = Dqn.Personality(trainer.Weights);
        if (personality.Length != 6 || personality.Any(value => value < 0 || value > 100))
            throw new InvalidOperationException("性格測定の結果が範囲外です。");
        var settings = BattleSettings.Default();
        settings.Weights = trainer.Weights;
        var copy = settings.Clone();
        if (!copy.HasBrain || copy.Trained || !copy.SamePolicy(settings) ||
            ReferenceEquals(copy.Weights, settings.Weights))
            throw new InvalidOperationException("学習した重みの複製に失敗しました。");
        return settings;
    }

    private static void CheckWire(BattleSettings learned)
    {
        var parser = typeof(ParamonGame).GetMethod("ReadPeer", BindingFlags.NonPublic | BindingFlags.Static);
        int version = (int)typeof(ParamonGame)
                          .GetField("WireVersion", BindingFlags.NonPublic | BindingFlags.Static)
                          .GetRawConstantValue();
        BattleSettings Parse(BattleSettings settings, int profileVersion)
        {
            string json = @"{""Version"":" + profileVersion + @",""Name"":""A"",""Outfit"":[1,0,0,0,0,2]," +
                          @"""Settings"":" + JsonUtility.ToJson(settings) + "}";
            object profile = parser.Invoke(null, new object[] { json });
            return profile == null ? null
                                   : (BattleSettings)profile.GetType().GetField("Settings").GetValue(profile);
        }
        if (Parse(learned, version)?.SamePolicy(learned) != true || Parse(learned, 2) != null ||
            Parse(BattleSettings.Default(), version)?.HasBrain != false)
            throw new InvalidOperationException("通信プロフィールを正しく受理・拒否できません。");
        var invalid = learned.Clone();
        invalid.Weights = new float[Dqn.WeightCount - 1];
        if (Parse(invalid, version) != null)
            throw new InvalidOperationException("長さが異なる重みを受信しました。");
    }

    private static void CheckDqnBattles()
    {
        int[] rewards = { 3, -1, 2, 1, -3, -2 };
        var trainer = new Dqn(79, rewards);
        var player = BattleSettings.Default();
        var opponent = BattleSettings.Default();
        opponent.Weights = (float[])trainer.Weights.Clone();
        float[] frozenOpponent = (float[])opponent.Weights.Clone();
        int enemyCount = BattleSimulation.Enemies.Count;
        for (int episode = 0; episode <= enemyCount; episode++)
        {
            bool mirror = episode == enemyCount;
            trainer.Begin(episode, enemyCount + 1);
            var match = BattleSimulation.Train(player, mirror ? -1 : episode, mirror ? opponent : null,
                                               23087 + episode, trainer);
            CheckDecisions(match.Decisions, match.Frames.Count, false);
            if (mirror)
                CheckDecisions(match.EnemyDecisions, match.Frames.Count, true);
            else if (match.EnemyDecisions.Count != 0)
                throw new InvalidOperationException("従来の練習相手にDQNの判断が入りました。");
            var frames = match.Frames;
            int approachTick = 0, refillTick = 0;
            foreach (var decision in match.Decisions)
            {
                if (decision.Action != AgentAction.Approach)
                    continue;
                var start = frames[decision.Tick - 1];
                var end = frames[decision.Tick];
                var rival = new Vector2(start.EnemyX, start.EnemyZ);
                if (Vector2.Distance(rival, new Vector2(start.PlayerX, start.PlayerZ)) > 2.05f &&
                    Vector2.Distance(rival, new Vector2(end.PlayerX, end.PlayerZ)) <= 2.05f)
                {
                    approachTick = decision.Tick;
                    break;
                }
            }
            for (int tick = 1; tick < frames.Count; tick++)
            {
                if (frames[tick - 1].Ammo <= 6 && frames[tick].Ammo > frames[tick - 1].Ammo)
                {
                    refillTick = tick;
                    break;
                }
            }

            int lastTick = 0;
            var totals = new float[Dqn.RewardCount];
            foreach (var reward in trainer.RewardEvents)
            {
                int tick = reward.Tick;
                if (tick < 1 || tick < lastTick || tick >= frames.Count)
                    throw new InvalidOperationException("報酬を表示する順序、時刻が不正です。");
                float amount = reward.Kind switch {
                    RewardEvent.Attack => (frames[tick - 1].EnemyHp - frames[tick].EnemyHp) / 10f,
                    RewardEvent.Approach => tick == approachTick ? 1 : 0,
                    RewardEvent.Refill => tick == refillTick ? 1 : 0,
                    RewardEvent.Health => tick == frames.Count - 1 ? match.PlayerHp / 10f : 0,
                    _ => 1
                };
                int index = (int)reward.Kind;
                float expectedPoints = rewards[index] * amount;
                if (amount <= 0 || Math.Abs(reward.Points - expectedPoints) > .00001f)
                    throw new InvalidOperationException(
                        $"{reward.Kind} の配点が試合の記録と一致しません。{tick} tick で {reward.Points} 点、期待値 {expectedPoints} 点。");
                totals[index] += reward.Points;
                lastTick = tick;
            }
            float[] expected = { (match.EnemyMaxHp - match.EnemyHp) / 10f,
                                 match.PlayerStats.Blocks,
                                 match.PlayerStats.Dodges,
                                 approachTick > 0 ? 1 : 0,
                                 refillTick > 0 ? 1 : 0,
                                 match.PlayerHp / 10f };
            for (int i = 0; i < totals.Length; i++)
                if (Math.Abs(totals[i] - rewards[i] * expected[i]) > .001f)
                    throw new InvalidOperationException(
                        $"{(RewardEvent)i} の合計が試合の記録と一致しません。");
            if (Math.Abs(totals.Sum() - trainer.Score) > .001f)
                throw new InvalidOperationException("報酬の内訳と合計が一致しません。");
        }
        if (!opponent.Weights.SequenceEqual(frozenOpponent) || trainer.Weights.SequenceEqual(frozenOpponent))
            throw new InvalidOperationException("練習で学習側と相手の重みを分けられていません。");

        player.Weights = (float[])trainer.Weights.Clone();
        float[] frozenPlayer = (float[])player.Weights.Clone();
        var fixedMatch = BattleSimulation.Run(player, opponent, 23087);
        var replay = BattleSimulation.Run(player, opponent, 23087);
        CheckDecisions(fixedMatch.Decisions, fixedMatch.Frames.Count, true);
        CheckDecisions(fixedMatch.EnemyDecisions, fixedMatch.Frames.Count, true);
        if (!SameTrace(fixedMatch, replay) || !SameDecisions(fixedMatch.Decisions, replay.Decisions) ||
            !SameDecisions(fixedMatch.EnemyDecisions, replay.EnemyDecisions) ||
            !player.Weights.SequenceEqual(frozenPlayer) || !opponent.Weights.SequenceEqual(frozenOpponent))
            throw new InvalidOperationException("固定対戦で判断または重みが変わりました。");

        static bool SameDecisions(System.Collections.Generic.List<Decision> a,
                                  System.Collections.Generic.List<Decision> b) =>
            a.Count == b.Count &&
            a.Zip(b, (left, right) => left.Tick == right.Tick && left.Mask == right.Mask &&
                                      left.Action == right.Action && left.Q.SequenceEqual(right.Q))
                .All(same => same);

        static void CheckDecisions(System.Collections.Generic.List<Decision> decisions, int frames,
                                   bool greedy)
        {
            if (decisions.Count == 0)
                throw new InvalidOperationException("DQNの判断が記録されていません。");
            int previous = 0;
            foreach (var decision in decisions)
            {
                int chosen = (int)decision.Action;
                if (decision.Tick <= previous || decision.Tick >= frames ||
                    decision.Q.Length != Dqn.ActionCount ||
                    decision.Q.Any(q => float.IsInfinity(q) || float.IsNaN(q)) ||
                    (decision.Mask & (1 << chosen)) == 0)
                    throw new InvalidOperationException("判断ログの時刻、Q値、合法手が不正です。");
                if (greedy)
                    for (int i = 0; i < decision.Q.Length; i++)
                        if ((decision.Mask & (1 << i)) != 0 && decision.Q[i] > decision.Q[chosen])
                            throw new InvalidOperationException(
                                "固定対戦でQ値が最大の合法手を選びませんでした。");
                previous = decision.Tick;
            }
        }
    }

    private static (BattleSettings attack, BattleSettings evade) CheckVisibleTraining()
    {
        const int seed = 23088, wolf = 1, dragon = 2, cobra = 15;
        var guide = new RewardTraining(15, 1, 2, 3, 4, 5);
        var lost = guide.Begin(cobra, seed);
        var show = guide.Begin(cobra, seed);
        var result = show.Battle;
        var frozen = BattleSimulation.Run(BattleSettings.Default(), cobra, seed);
        if (result.Frames[0].Time != 0 || result.Frames.Count <= 1 ||
            result.Frames[result.Frames.Count - 1].Time != result.Duration ||
            lost.Complete(lost.Battle, lost.Battle.Duration - .1f) != null ||
            show.Complete(frozen, result.Duration) != null || show.Complete(result, float.NaN) != null ||
            !SameTrace(lost.Battle, result))
            throw new InvalidOperationException(
                "表示されていない練習試合が反映されたか、再試行が変わりました。");
        int[] counts = guide.Counts(result);
        var stats = result.PlayerStats;
        int expected = (result.Won ? 15 : 0) + Math.Min(stats.Hits, 8) + 2 * Math.Min(stats.Dodges, 4) +
                       3 * Math.Min(stats.Blocks, 4) + (result.Won && result.PlayerHp >= 50 ? 4 : 0) +
                       (result.Won && result.Duration <= 12 ? 5 : 0);
        if (guide.Reward(result) != expected ||
            counts.Zip(new[] { 15, 1, 2, 3, 4, 5 }, (n, w) => n * w).Sum() != expected)
            throw new InvalidOperationException("表示するポイントの内訳と、学習に使った得点が一致しません。");

        var first = show.Complete(result, result.Duration);
        if (first?.Valid() != true || first.Completed != 1 || first.ByEnemy[cobra] != 1 ||
            first.ByEnemy[wolf] != 0 || first.ByEnemy[dragon] != 0 || first.Visits.Sum() <= 0 ||
            show.Complete(result, result.Duration) != null)
            throw new InvalidOperationException("指定した相手との完走1戦を一度だけ学習できません。");
        var original = JsonUtility.ToJson(first);
        var restored = JsonUtility.FromJson<RewardTraining.Memory>(original);
        var attack = RewardTraining.Policy(first);
        if (restored?.Valid() != true || !attack.SamePolicy(RewardTraining.Policy(restored)))
            throw new InvalidOperationException("アプリを開き直したときに学習状態が変わりました。");
        var trial = BattleSimulation.Run(attack, dragon, seed);
        if (!SameTrace(trial, BattleSimulation.Run(attack, dragon, seed)) ||
            original != JsonUtility.ToJson(first))
            throw new InvalidOperationException("腕だめしで作戦が変わるか、再現できません。");

        var next = guide.Begin(wolf, seed, restored);
        var twice = next.Complete(next.Battle, next.Battle.Duration);
        if (twice?.Completed != 2 || twice.ByEnemy[cobra] != 1 || twice.ByEnemy[wolf] != 1 ||
            twice.ByEnemy[dragon] != 0 || original != JsonUtility.ToJson(restored))
            throw new InvalidOperationException("次の1戦で選んだ相手だけを記録できません。");
        var alternate = new RewardTraining(0, 0, 5);
        var reset = alternate.Begin(dragon, seed);
        var startedOver = reset.Complete(reset.Battle, reset.Battle.Duration);
        if (startedOver?.Completed != 1 || startedOver.ByEnemy[cobra] != 0 ||
            startedOver.ByEnemy[dragon] != 1)
            throw new InvalidOperationException("配点変更後の学習に前の相手が混ざっています。");
        UnityEngine.Debug.Log("観戦学習検証：全コマ、完走1回、途中終了、決着の再表示、保存・復元、" +
                              "腕だめし、相手の選び直し、配点の別実験");
        return (attack, RewardTraining.Policy(startedOver));
    }

    private static bool SameTrace(BattleResult a, BattleResult b) =>
        a.Frames.Count == b.Frames.Count
        && a.Frames
               .Zip(b.Frames, (x, y) => x.Time == y.Time && x.PlayerHp == y.PlayerHp &&
                                        x.EnemyHp == y.EnemyHp && x.PlayerAction == y.PlayerAction &&
                                        x.EnemyAction == y.EnemyAction)
               .All(same => same);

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
