using System;
using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    [Serializable]
    private sealed class TrainingReport
    {
        public int Win, Hit, Dodge, Block, Healthy, Quick;
        public int RewardVersion, Rival, Outcome;
        public RewardTraining.Memory Memory;
        public int[] Counts;

        public bool HasWeights() =>
            Win >= 0 && Win <= 30 && Win % 5 == 0 && Hit >= 0 && Hit <= 5 && Dodge >= 0 && Dodge <= 5 &&
            Block >= 0 && Block <= 5 && Healthy >= 0 && Healthy <= 5 && Quick >= 0 && Quick <= 5 &&
            Win + Hit + Dodge + Block + Healthy + Quick > 0;
        public bool Usable() => RewardVersion == 3 && HasWeights() && Memory?.Valid() == true &&
                                Counts?.Length == 6 && Rival >= 0 && Rival < BattleSimulation.Enemies.Count
                                && Memory.ByEnemy[Rival] > 0;
    }

    // 記録をめくるだけでは「続きから」で使うAIを変えない。
    private int? viewedGeneration;
    private bool DraftValid => Array.Exists(rewardCards, points => points != 0);
    private int ActiveGenerationIndex =>
        player.Settings.HasBrain
            ? player.Generations.FindLastIndex(generation => generation.Settings.SamePolicy(player.Settings))
            : -1;

    private bool AlreadyPracticed(int opponent)
    {
        int index = ActiveGenerationIndex;
        if (index >= 0)
            return player.Generations[index].Rivals?[opponent] > 0;
        return player.Report?.Usable() == true && player.Report.Memory.ByEnemy[opponent] > 0;
    }

    private static readonly int[] LegacyRewardIds = { 0, 5, 6, 7, 8, 21 };

    private void LoadRewards(Generation generation)
    {
        if (generation.HasRewardPoints)
        {
            generation.Rewards.CopyTo(rewardCards, 0);
            return;
        }

        // 旧6項目の空振り・被弾・エネルギー切れを新項目の配点に流用しない。
        Array.Clear(rewardCards, 0, rewardCards.Length);
        bool six = generation.Rewards.Length == Dqn.RewardCount;
        rewardCards[(int)RewardEvent.Attack] = generation.Rewards[0];
        rewardCards[(int)RewardEvent.Block] = generation.Rewards[six ? 3 : 7];
        rewardCards[(int)RewardEvent.Dodge] = generation.Rewards[six ? 2 : 6];
        if (!six)
        {
            rewardCards[(int)RewardEvent.Approach] = generation.Rewards[10];
            rewardCards[(int)RewardEvent.Refill] = generation.Rewards[20];
        }
    }

    private void ResetDraft()
    {
        viewedGeneration = null;
        generationIndex = ActiveGenerationIndex;
        if (generationIndex < 0)
            generationIndex = player.Generations.Count - 1;
        Array.Clear(rewardCards, 0, rewardCards.Length);
        if (generationIndex >= 0)
            LoadRewards(SelectedGeneration);
        else
        {
            rewardCards[(int)RewardEvent.Attack] = 1;
            rewardCards[(int)RewardEvent.Dodge] = 1;
        }
    }

    [Serializable]
    private sealed class Generation
    {
        public BattleSettings Settings;
        public BattleSettings Initial;
        public int[] RewardCounts;
        public float[] RewardPoints;
        public bool HasRewardPoints => RewardPoints?.Length == Dqn.RewardCount;
        public int[] Rivals;
        public float[] Scores;
        public int[] Before;
        public int[] After;
        public int[] Rewards;
        public float Score;
    }

    private const int TrainingBattles = 120;
    private const int InitialBrainSeed = 24027;
    private readonly int[] rewardCards = new int[Dqn.RewardCount];
    private readonly bool[] trainingRivals = new bool[BattleSimulation.Enemies.Count];
    private readonly float[] rewardTotals = new float[Dqn.RewardCount];
    private readonly int[] rivalTotals = new int[BattleSimulation.Enemies.Count];
    private readonly List<float> scoreSamples = new List<float>();
    private int[] initialPersonality, currentPersonality;
    private readonly List<(int Tick, RewardEvent Kind, float Points)> clipRewards = new();
    private readonly float[] visiblePoints = new float[Dqn.RewardCount];
    private readonly int[] lastRewardTick = new int[Dqn.RewardCount];
    private readonly float[] lastRewardPoints = new float[Dqn.RewardCount];
    private enum TrainingMode
    {
        Automatic,
        Selected,
        Untrained
    }

    private TrainingMode trainingMode;
    private readonly bool[] rosterDraft = new bool[BattleSimulation.Enemies.Count];
    private int trainingRosterPage, generationIndex;
    private int completedTraining, trainingClipFrame;
    private bool editTrainingRoster, resumeTraining, generationDetails;
    private float trainingClipTime, trainingClipEnd, rewardAnimationTime;
    private int nextClipReward;
    private int rewardHint;
    private float rewardHintUntil;
    private Dqn trainer;
    private System.Random trainingRandom;
    private BattleSettings trainingSetup, trainingInitial, trainingOpponent;
    private BattleResult trainingClip;
    private int trainingClipRival;
    private float trainingScore;

    private Generation SelectedGeneration =>
        generationIndex >= 0 ? player.Generations[generationIndex] : null;
    private static string AgentActionName(int action) => L.T($"dqn.action{action}");

    private Action CaptureLearningView()
    {
        var view = (viewedGeneration, editTrainingRoster, trainingMode, resumeTraining, generationDetails);
        var comparison = (referenceNumber, undoReference);
        return () =>
        {
            (viewedGeneration, editTrainingRoster, trainingMode, resumeTraining, generationDetails) = view;
            (referenceNumber, undoReference) = comparison;
        };
    }

    private void StartPractice(int seed)
    {
        if (!DraftValid)
            return;
        if (page == Page.Learning && !capture)
            RememberPage();
        trainer = new Dqn(seed, rewardCards, resumeTraining ? SelectedGeneration?.Settings.Weights : null);
        trainingSetup = BattleSettings.Default();
        trainingInitial = trainingSetup.Clone();
        trainingInitial.Weights = (float[])trainer.Weights.Clone();
        trainingOpponent = trainingMode == TrainingMode.Untrained ? InitialBrainSettings() : null;
        trainingRandom = new System.Random(seed);
        scoreSamples.Clear();
        initialPersonality = currentPersonality = Dqn.Personality(trainer.Weights);
        Array.Clear(rewardTotals, 0, rewardTotals.Length);
        Array.Clear(rivalTotals, 0, rivalTotals.Length);
        if (resumeTraining && SelectedGeneration?.Rivals != null)
            Array.Copy(SelectedGeneration.Rivals, rivalTotals, rivalTotals.Length);
        completedTraining = 0;
        trainingScore = 0;
        trainingClip = null;
        viewedGeneration = null;
        if (page != Page.Learning)
            Go(Page.Learning);
    }

    private BattleSettings InitialBrainSettings()
    {
        var initial = new Dqn(InitialBrainSeed, rewardCards);
        var setup = BattleSettings.Default();
        setup.Weights = (float[])initial.Weights.Clone();
        return setup;
    }

    private void WatchBaseline()
    {
        var setup = InitialBrainSettings();
        enemy = 0;
        networkBattle = localSecond = false;
        viewedGeneration = null;
        StartBattle(BattleSimulation.Run(setup, enemy, FixedSeed(enemy)), GameCopy.EnemyName(enemy),
                    FixedSeed(enemy), leftSettings: setup);
        speed = 3;
    }

    private void UpdateTraining(bool preparation = false)
    {
        bool nextClip = completedTraining == 0 || (completedTraining + 1) % 12 == 0;
        if (!preparation && trainingClip != null)
        {
            float step = Time.unscaledDeltaTime * 2;
            if (trainingClipTime < trainingClipEnd)
            {
                DisplayTrainingClip(Mathf.Min(trainingClipEnd, trainingClipTime + step));
                return;
            }

            // 試合が止まっても報酬の演出は進め、次の映像で最後の得点を隠さない。
            rewardAnimationTime += step;
            if ((nextClip || completedTraining == TrainingBattles) && nextClipReward > 0 &&
                rewardAnimationTime - clipRewards[nextClipReward - 1].Tick / 10f < .8f)
                return;
        }
        if (completedTraining == TrainingBattles)
        {
            trainingSetup.Weights = (float[])trainer.Weights.Clone();
            player.Generations.Add(new Generation {
                Settings = trainingSetup.Clone(), Before = initialPersonality, After = currentPersonality,
                Score = trainingScore, Rewards = (int[])rewardCards.Clone(), Initial = trainingInitial,
                Scores = scoreSamples.ToArray(), RewardPoints = (float[])rewardTotals.Clone(),
                Rivals = (int[])rivalTotals.Clone()
            });
            player.Settings = trainingSetup;
            player.Report = null;
            generationIndex = player.Generations.Count - 1;
            trainer = null;
            viewedGeneration = generationIndex;
            generationDetails = false;
            Stage.Hide();
            PersistPlayer();
            return;
        }

        int rival = trainingRandom.Next(trainingRivals.Length);
        if (trainingMode == TrainingMode.Selected)
        {
            while (!trainingRivals[rival])
                rival = trainingRandom.Next(trainingRivals.Length);
        }
        if (trainingOpponent == null)
            rivalTotals[rival]++;
        trainer.Begin(completedTraining, TrainingBattles);
        var battle =
            BattleSimulation.Train(trainingSetup, rival, trainingOpponent, trainingRandom.Next(), trainer);
        trainingScore += trainer.Score;
        scoreSamples.Add(trainer.Score);
        completedTraining++;
        if (nextClip)
        {
            currentPersonality = Dqn.Personality(trainer.Weights);
            trainingClip = battle;
            trainingClipRival = rival;
            // 次の試合でDQNの記録が消えても、映っている試合の報酬だけを表示する。
            clipRewards.Clear();
            clipRewards.AddRange(trainer.RewardEvents);
            rewardTotals.CopyTo(visiblePoints, 0);
            Array.Fill(lastRewardTick, -100);
            nextClipReward = 0;
            trainingClipFrame = clipRewards.Count == 0 ? 0 : Mathf.Max(0, clipRewards[0].Tick - 10);
            // 冒頭の得点だけでなく、試合終了時の体力の報酬も見せる。
            if (completedTraining % 24 == 0 && clipRewards.Count > 0 &&
                clipRewards[clipRewards.Count - 1].Kind == RewardEvent.Health)
            {
                trainingClipFrame = Mathf.Max(0, battle.Frames.Count - 31);
                while (clipRewards[nextClipReward].Tick < trainingClipFrame)
                {
                    var reward = clipRewards[nextClipReward++];
                    visiblePoints[(int)reward.Kind] += reward.Points;
                }
            }
            rewardAnimationTime = trainingClipTime = battle.Frames[trainingClipFrame].Time;
            trainingClipEnd = Mathf.Min(trainingClipTime + 3.4f, battle.Duration);
            if (!preparation)
                ShowTrainingClip();
        }
        foreach (var reward in trainer.RewardEvents)
            rewardTotals[(int)reward.Kind] += reward.Points;
    }

    private void ShowTrainingClip()
    {
        Stage.Show(0, trainingOpponent == null ? trainingClipRival + 1 : 0, player.Outfit, player.Outfit,
                   arena: arena);
        Stage.Display(trainingClip.Frames, trainingClipFrame, false, trainingClipTime, true);
    }

    private void DisplayTrainingClip(float seconds)
    {
        rewardAnimationTime = trainingClipTime =
            Mathf.Clamp(seconds, trainingClipTime, trainingClip.Duration);
        var frames = trainingClip.Frames;
        while (trainingClipFrame + 1 < frames.Count && frames[trainingClipFrame + 1].Time <= trainingClipTime)
            trainingClipFrame++;
        Stage.Display(frames, trainingClipFrame, false, trainingClipTime, false);
        while (nextClipReward < clipRewards.Count && clipRewards[nextClipReward].Tick <= trainingClipFrame)
        {
            var reward = clipRewards[nextClipReward++];
            int i = (int)reward.Kind;
            visiblePoints[i] += reward.Points;
            if (lastRewardTick[i] != reward.Tick)
                lastRewardPoints[i] = 0;
            lastRewardPoints[i] += reward.Points;
            lastRewardTick[i] = reward.Tick;
            if (!capture)
                PlayRewardSound(reward.Points > 0);
        }
    }

    private void Learning()
    {
        if (trainer != null)
        {
            TrainingProgress();
            return;
        }
        if (viewedGeneration.HasValue)
        {
            Generations();
            return;
        }
        if (editTrainingRoster)
        {
            TrainingRoster();
            return;
        }
        if (Button(R(521, 28, 187, 73), L.T("lab.save_preset"), slate, 17))
            Go(Page.Presets);
        if (Button(R(718, 28, 213, 73), L.T("dqn.generations"), slate, 20, player.Generations.Count > 0))
        {
            RememberPage();
            viewedGeneration = generationIndex;
            return;
        }
        if (Button(R(941, 28, 231, 73), L.T("dqn.baseline"), slate, 19))
        {
            WatchBaseline();
            return;
        }

        Panel(R(28, 126, 698, 565));
        Text(R(52, 140, 185, 50), L.T("dqn.cards"), 27, gold, false, true);
        bool showHint = Time.unscaledTime < rewardHintUntil;
        string hint = showHint ? $"grow.hint{rewardHint}" : DraftValid ? "grow.effect" : "grow.empty";
        Text(R(220, 140, 486, 50), L.T(hint), 20, showHint ? aqua : DraftValid ? muted : gold, true, true);
        for (int i = 0; i < rewardCards.Length; i++)
        {
            float x = 48 + i % 3 * 222;
            float y = 198 + i / 3 * 241;
            int points = rewardCards[i];
            Color accent = points > 0 ? gold : points < 0 ? coral : muted;
            var card = R(x, y, 214, 232);
            Plate(card, points == 0 ? slate : Color.Lerp(slate, accent, .6f), 17, graphite);
            Plate(Inset(card, 3), ink, 14);
            RewardIcon(R(x + 54, y + 2, 106, 106), i);
            Text(R(x + 8, y + 105, 198, 48), L.T($"grow.reward{i}"), 22, white, true, true);
            bool selected = showHint && i == rewardHint;
            Plate(R(x + 171, y + 11, 32, 32), selected ? aqua : slate, 16);
            Text(R(x + 171, y + 10, 32, 32), "?", 20, selected ? ink : white, true, true);
            if (Press(R(x, y, 214, 153)))
            {
                rewardHint = i;
                rewardHintUntil = selected ? 0 : Time.unscaledTime + 4;
            }
            if (Button(R(x + 6, y + 155, 68, 70), "−", slate, 29, points > -5))
                rewardCards[i]--;
            Text(R(x + 73, y + 152, 68, 65), points.ToString("+0;-0;0"), 33, accent, true, true);
            if (Button(R(x + 140, y + 155, 68, 70), "+", slate, 29, points < 5))
                rewardCards[i]++;
        }

        Panel(R(746, 126, 426, 565));
        Text(R(770, 140, 261, 50), L.T("dqn.rival"), 25, aqua, false, true);
        var preview = R(766, 202, 386, 238);
        Plate(preview, ink, 15);
        if (trainingMode == TrainingMode.Untrained)
            Head(R(844, 206, 230, 230), player.Outfit);
        else
        {
            int count = trainingMode == TrainingMode.Automatic ? trainingRivals.Length : 0;
            if (trainingMode == TrainingMode.Selected)
                foreach (bool selected in trainingRivals)
                    if (selected)
                        count++;
            Text(R(1034, 140, 114, 50), L.F("grow.count", count), 20, white, true, true);
            int visible = Mathf.Min(3, count);
            float width = Mathf.Min(222, 380f / visible);
            float start = preview.center.x - width * visible / 2;
            int shown = 0;
            for (int i = 0; i < trainingRivals.Length && shown < visible; i++)
            {
                if (trainingMode == TrainingMode.Selected && !trainingRivals[i])
                    continue;
                Portrait(R(start + shown * width + 3, preview.center.y - width / 2 + 3, width - 6, width - 6),
                         i + 1);
                shown++;
            }
        }
        if (Button(R(764, 461, 191, 85), L.T("dqn.rival0"),
                   trainingMode == TrainingMode.Automatic ? aqua : slate, 21))
            trainingMode = TrainingMode.Automatic;
        if (Button(R(963, 461, 191, 85), L.T("dqn.rival3"),
                   trainingMode == TrainingMode.Untrained ? aqua : slate, 21))
            trainingMode = TrainingMode.Untrained;
        if (Press(preview) ||
            Button(R(764, 557, 390, 104), L.T("dqn.rival1"),
                   trainingMode == TrainingMode.Selected ? aqua : white, 25, symbol: ButtonIcon.NextPage))
        {
            RememberPage();
            trainingRivals.CopyTo(rosterDraft, 0);
            editTrainingRoster = true;
            return;
        }

        Panel(R(28, 711, 698, 105));
        Head(R(44, 710, 106, 106), player.Outfit);
        if (Button(R(157, 726, 265, 78), L.T("dqn.random"), resumeTraining ? slate : aqua, 22))
            resumeTraining = false;
        if (Button(R(435, 726, 268, 78), L.T("dqn.resume"), resumeTraining ? aqua : slate, 22,
                   SelectedGeneration != null))
            resumeTraining = true;
        if (Button(R(746, 710, 426, 110), L.T("dqn.start"), orange, 28, DraftValid, ButtonIcon.Play))
            StartPractice(player.Generations.Count == 0 ? InitialBrainSeed
                                                        : UnityEngine.Random.Range(1, int.MaxValue));
    }

    private void RewardIcon(Rect area, int index)
    {
        if (index == (int)RewardEvent.Health)
            StatIcon(area, 1);
        else
            MoveIcon(area,
                     (RewardEvent)index switch { RewardEvent.Attack => 0, RewardEvent.Block => 1,
                                                 RewardEvent.Dodge => 2, RewardEvent.Approach => 6,
                                                 RewardEvent.Refill => 4,
                                                 _ => throw new ArgumentOutOfRangeException(nameof(index)) });
    }

    private void TrainingRoster()
    {
        int count = 0;
        foreach (bool selected in rosterDraft)
            if (selected)
                count++;
        if (count > 0 && Button(R(945, 28, 227, 73), L.T("grow.clear"), slate, 19))
            Array.Clear(rosterDraft, 0, rosterDraft.Length);
        Panel(R(28, 126, 1144, 565));
        for (int i = 0; i < EnemiesPerPage; i++)
        {
            int rival = trainingRosterPage * EnemiesPerPage + i;
            float x = 47 + i % 5 * 222;
            float y = 150 + i / 5 * 257;
            Rect area = R(x, y, 218, 245);
            if (Press(area))
                rosterDraft[rival] = !rosterDraft[rival];
            bool selected = rosterDraft[rival];
            area = Down(area) ? Inset(area, 3) : Rebound(area);
            Plate(area, selected ? gold : slate, 16, graphite);
            Plate(Inset(area, 4), ink, 13);
            Portrait(R(area.x + 14, area.y + 6, area.width - 28, area.height - 65), rival + 1);
            var label = R(area.x + 5, area.yMax - 58, area.width - 10, 53);
            Plate(label, selected ? gold : slate, 10);
            Text(label, GameCopy.EnemyName(rival), 20, selected ? ink : white, true, true);
            if (selected)
                SelectionTick(new Vector2(area.xMax - 23, area.y + 23));
        }
        Panel(R(28, 711, 346, 105));
        RosterPages(R(50, 728, 302, 73), ref trainingRosterPage);
        Panel(R(395, 711, 335, 105));
        Text(R(405, 718, 315, 90), L.F("grow.selection", count), 23, aqua, true, true);
        if (Button(R(750, 710, 422, 110), L.T("dqn.done"), orange, 27, count > 0))
        {
            rosterDraft.CopyTo(trainingRivals, 0);
            trainingMode = TrainingMode.Selected;
            navigationHistory.Pop();
            editTrainingRoster = false;
        }
    }

    private void TrainingProgress()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Panel(R(520, 22, 652, 80));
        Gauge(R(546, 50, 405, 22), completedTraining, TrainingBattles, gold, ink);
        Text(R(963, 28, 187, 64), $"{completedTraining} / {TrainingBattles}", 26, white, true, true);

        if (trainingClip == null)
            return;
        var frame = trainingClip.Frames[trainingClipFrame];
        var trail = trainingClip.Frames[Mathf.Max(0, trainingClipFrame - 4)];
        Plate(R(28, 124, 408, 76), ink, 16);
        Head(R(30, 119, 86, 86), player.Outfit);
        HealthTrack(R(120, 151, 295, 22), frame.PlayerHp, trainingClip.PlayerMaxHp, trail.PlayerHp, orange);
        Plate(R(764, 124, 408, 76), ink, 16);
        var rival = R(1096, 128, 68, 68);
        if (trainingOpponent == null)
            Portrait(rival, trainingClipRival + 1);
        else
            Head(rival, player.Outfit);
        HealthTrack(R(785, 151, 295, 22), frame.EnemyHp, trainingClip.EnemyMaxHp, trail.EnemyHp, aqua);
        Plate(R(452, 124, 296, 76), ink, 16);
        PersonalityIcon(R(464, 130, 64, 64), PersonalityAxis(currentPersonality));
        Text(R(532, 129, 202, 66), PersonalityName(currentPersonality), 22, aqua, true, true);

        Panel(R(28, 709, 1144, 109));
        for (int i = 0; i < rewardCards.Length; i++)
        {
            float x = 48 + i * 185;
            float age = rewardAnimationTime - lastRewardTick[i] / 10f;
            Color accent = rewardCards[i] > 0 ? gold : coral;
            float pulse = 1 - Mathf.SmoothStep(0, 1, age / .6f);
            Plate(R(x, 728, 178, 71), Color.Lerp(ink, accent, pulse * .48f), 13);
            float size = 62 + pulse * 14;
            Color tint = GUI.color;
            if (rewardCards[i] == 0)
                GUI.color *= new Color(1, 1, 1, .38f);
            RewardIcon(R(x + 38 - size / 2, 763 - size / 2, size, size), i);
            GUI.color = tint;
            Text(R(x + 75, 730, 96, 65), rewardCards[i] == 0 ? "−" : visiblePoints[i].ToString("+0.#;-0.#;0"),
                 21, rewardCards[i] == 0 ? muted : white, true, true);

            if (age >= 1.65f)
                continue;
            float y = 631 - 41 * Mathf.SmoothStep(0, 1, age / .46f) - 14 * age;
            GUI.color *= new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, (age - 1.2f) / .45f));
            Plate(R(x + 5, y, 168, 71), accent, 26, graphite);
            Plate(R(x + 8, y + 3, 162, 65), ink, 23);
            RewardIcon(R(x + 10, y + 3, 65, 65), i);
            Text(R(x + 75, y, 86, 68), lastRewardPoints[i].ToString("+0.##;-0.##"), 31, accent, true, true);
            GUI.color = tint;
        }
    }

    private static int PersonalityAxis(int[] scores)
    {
        int highest = 0;
        for (int i = 1; i < scores.Length; i++)
            if (scores[i] > scores[highest])
                highest = i;
        return highest;
    }

    private static string PersonalityName(int[] scores) => L.T($"dqn.type{PersonalityAxis(scores)}");

    private void Generations()
    {
        int index = viewedGeneration.Value;
        if (Button(R(525, 28, 90, 73), "", enabled: index > 0, symbol: ButtonIcon.PreviousPage))
            index--;
        if (Button(R(813, 28, 90, 73), "", enabled: index + 1 < player.Generations.Count,
                   symbol: ButtonIcon.NextPage))
            index++;
        viewedGeneration = index;
        Text(R(617, 28, 194, 66), $"{index + 1} / {player.Generations.Count}", 25, white, true, true);
        if (Button(R(923, 28, 249, 73), L.T(generationDetails ? "visual.close" : "visual.details"), slate,
                   21))
            generationDetails = !generationDetails;
        var generation = player.Generations[index];
        Panel(R(28, 127, 1144, 561));
        if (generationDetails)
        {
            PersonalityTable(R(49, 152, 610, 445), generation.Before, generation.After, L.T("dqn.before"),
                             L.T("dqn.after"));
            decimal displayedScore = generation.HasRewardPoints ? 0 : (decimal)generation.Score;
            if (generation.Scores?.Length > 1)
                DrawLearningCurve(R(711, 220, 405, 126), generation.Scores.Length,
                                  index => generation.Scores[index],
                                  Mathf.Min(0, Mathf.Min(generation.Scores)),
                                  Mathf.Max(1, Mathf.Max(generation.Scores)), gold);
            int row = 0;
            for (int i = 0; i < generation.Rewards.Length; i++)
            {
                if (generation.Rewards[i] == 0)
                    continue;
                float y = 368 + row * 49;
                if (generation.HasRewardPoints)
                {
                    RewardIcon(R(695, y, 45, 45), i);
                    Text(R(752, y, 150, 44), L.T($"grow.reward{i}"), 20, white);
                    Text(R(905, y, 69, 44), generation.Rewards[i].ToString("+0;-0"), 19, muted, true);
                    // 内訳を足した値と合計が一致するよう、表示するときだけ先に丸める。
                    decimal points = Math.Round((decimal)generation.RewardPoints[i], 2);
                    displayedScore += points;
                    Text(R(984, y, 165, 44), points.ToString("+0.##;-0.##;0"), 22, gold, true);
                }
                else
                {
                    int id = generation.Rewards.Length == Dqn.RewardCount ? LegacyRewardIds[i] : i;
                    Text(R(689, y, 300, 44), L.T($"dqn.reward{id}"), 17, white);
                    if (generation.RewardCounts?.Length == generation.Rewards.Length)
                        Text(R(990, y, 159, 44),
                             $"{generation.RewardCounts[i]} × {generation.Rewards[i]:+0;-0}", 18, gold, true);
                }
                row++;
            }
            Text(R(689, 148, 450, 52), L.F("dqn.score", displayedScore), 24, gold, true, true);
        }
        else
        {
            for (int side = 0; side < 2; side++)
            {
                float x = 51 + side * 597;
                Color accent = side == 0 ? orange : aqua;
                int[] scores = side == 0 ? generation.Before : generation.After;
                Plate(R(x, 149, 501, 153), ink, 20);
                PersonalityIcon(R(x + 15, 154, 143, 143), PersonalityAxis(scores));
                Text(R(x + 161, 157, 320, 55), L.T(side == 0 ? "dqn.before" : "dqn.after"), 23, white, true,
                     true);
                Text(R(x + 161, 214, 320, 73), PersonalityName(scores), 34, accent, true, true);
            }
            Badge(R(564, 189, 72, 72), ButtonIcon.NextPage);
            for (int axis = 0; axis < generation.Before.Length; axis++)
            {
                float x = 51 + axis % 3 * 370;
                float y = 321 + axis / 3 * 178;
                Plate(R(x, y, 358, 165), ink, 16);
                PersonalityIcon(R(x + 29, y + 7, 63, 63), axis);
                Text(R(x + 97, y + 12, 230, 56), L.T($"dqn.axis{axis}"), 23, white, false, true);
                Gauge(R(x + 28, y + 81, 302, 22), generation.Before[axis], 100, orange);
                Gauge(R(x + 28, y + 118, 302, 22), generation.After[axis], 100, aqua);
            }
        }
        bool active = player.Settings.SamePolicy(generation.Settings);
        if (Button(R(28, 709, 270, 100), L.T("grow.continue"), aqua, 21))
        {
            generationIndex = index;
            LoadRewards(generation);
            resumeTraining = true;
            Redesign();
        }
        if (Button(R(310, 709, 238, 100), L.T(active ? "dqn.saved" : "dqn.use"), slate, 17, !active))
        {
            UseGeneration(index);
        }
        if (Button(R(560, 709, 322, 100), L.T(active ? "dqn.initialDuel" : "dqn.duel"), orange, 17,
                   !active || generation.Initial != null))
        {
            networkBattle = localSecond = false;
            var rival = active ? generation.Initial : generation.Settings;
            string name = L.T("grow.previous");
            int seed = SoloSeed(enemy);
            StartBattle(BattleSimulation.Run(player.Settings, rival, seed), name, seed,
                        opponentSettings: rival);
        }
        if (Button(R(894, 709, 278, 100), L.T("rl.testBattle"), aqua, 21))
        {
            UseGeneration(index);
            Go(Page.Enemies);
        }
    }

    private void UseGeneration(int index)
    {
        generationIndex = index;
        var generation = SelectedGeneration;
        player.Settings = generation.Settings.Clone();
        player.Report = null;
        LoadRewards(generation);
        PersistPlayer();
    }

    private void DrawLearningCurve(Rect area, int count, Func<int, float> sample, float min, float max,
                                   Color color)
    {
        if (Event.current.type != EventType.Repaint || count < 2)
            return;
        Plate(area, ink, 6);
        var previous =
            new Vector2(area.x, Mathf.Lerp(area.yMax, area.y, Mathf.InverseLerp(min, max, sample(0))));
        for (int i = 1; i < count; i++)
        {
            float x = Mathf.Lerp(area.x, area.xMax, i / (float)(count - 1));
            float y = Mathf.Lerp(area.yMax, area.y, Mathf.InverseLerp(min, max, sample(i)));
            var point = new Vector2(x, y);
            Beam(previous, point, 2, color);
            previous = point;
        }
    }

    private void Redesign()
    {
        if (navigationHistory.TryPeek(out var previous) && previous.Page == Page.Learning)
            navigationHistory.Pop();
        viewedGeneration = null;
        generationDetails = false;
    }

    private void PersonalityTable(Rect area, int[] first, int[] second, string left, string right)
    {
        float h = area.height / 7;
        float width = area.width / 3;
        Text(R(area.x + width, area.y, width, h), $"{left}  {PersonalityName(first)}", 16, orange, true,
             true);
        if (second != null)
            Text(R(area.x + 2 * width, area.y, width, h), $"{right}  {PersonalityName(second)}", 16, aqua,
                 true, true);
        for (int i = 0; i < first.Length; i++)
        {
            float y = area.y + (i + 1) * h;
            Plate(R(area.x, y, area.width, h - 3), ink, 8);
            Text(R(area.x + 10, y, width - 10, h), L.T($"dqn.axis{i}"), 22, white);
            Text(R(area.x + width, y, width, h), first[i].ToString(), 22, orange, true, true);
            if (second != null)
                Text(R(area.x + 2 * width, y, width, h), second[i].ToString(), 22, aqua, true, true);
        }
    }

    private void PolicyTable(Rect area, BattleSettings first, BattleSettings second, string left,
                             string right, bool reversed = false)
    {
        if (first.HasBrain || second?.HasBrain == true)
        {
            if (!first.HasBrain)
                PersonalityTable(area, Dqn.Personality(second.Weights), null, right, "");
            else
                PersonalityTable(area, Dqn.Personality(first.Weights),
                                 second?.HasBrain == true ? Dqn.Personality(second.Weights) : null, left,
                                 right);
            return;
        }
        float h = area.height / (RewardTraining.StateCount + 1);
        Plate(R(area.x, area.y, area.width, h - 2), ink, 8);
        Cell(0, 0, "HP", muted);
        Cell(1, 0, L.T("rl.energy"), muted);
        Cell(2, 0, L.T("rl.distance"), muted);
        Cell(3, 0, left, reversed ? aqua : orange);
        if (second != null)
            Cell(4, 0, right, reversed ? orange : aqua);
        for (int i = 0; i < RewardTraining.StateCount; i++)
        {
            if ((i & 1) == 0)
                Plate(R(area.x, area.y + (i + 1) * h, area.width, h), ink, 8);
            Cell(0, i + 1, (i & 4) != 0 ? L.T("rl.low") : L.T("rl.high"), muted);
            Cell(1, i + 1, (i & 2) != 0 ? L.T("rl.low") : L.T("rl.high"), muted);
            Cell(2, i + 1, (i & 1) != 0 ? L.T("rl.near") : L.T("rl.far"), muted);
            Cell(3, i + 1, GameCopy.Plan(first, i), reversed ? aqua : orange);
            if (second != null)
                Cell(4, i + 1, GameCopy.Plan(second, i), reversed ? orange : aqua);
        }
        void Cell(int x, int y, string value, Color color)
        {
            float w = area.width / (second == null ? 4 : 5);
            Text(R(area.x + x * w + 3, area.y + y * h, w - 6, h), value, 18, color, true, true);
        }
    }
}
}
