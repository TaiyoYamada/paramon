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

    private bool comparing;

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

    private void ResetDraft()
    {
        comparing = false;
        generationIndex = ActiveGenerationIndex;
        if (generationIndex < 0)
            generationIndex = player.Generations.Count - 1;
        Array.Clear(rewardCards, 0, rewardCards.Length);
        if (generationIndex >= 0)
            Array.Copy(player.Generations[generationIndex].Rewards, rewardCards, rewardCards.Length);
        else
        {
            rewardCards[0] = 1;
            rewardCards[6] = 1;
        }
    }

    [Serializable]
    private sealed class Generation
    {
        public BattleSettings Settings;
        public BattleSettings Initial;
        public int[] RewardCounts;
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
    private readonly int[] rewardTotals = new int[Dqn.RewardCount];
    private readonly int[] rivalTotals = new int[BattleSimulation.Enemies.Count];
    private readonly List<float> scoreSamples = new List<float>();
    private readonly List<int[]> personalitySamples = new List<int[]>();
    private int rewardPage, trainingRosterPage, trainingMode, generationIndex;
    private int completedTraining, trainingClipFrame;
    private bool editTrainingRoster, resumeTraining, sawBaseline, watchingBaseline;
    private float trainingClipTime;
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
        var view = (comparing, editTrainingRoster, generationIndex, trainingMode, resumeTraining);
        var comparison = (referenceNumber, undoReference);
        return () =>
        {
            (comparing, editTrainingRoster, generationIndex, trainingMode, resumeTraining) = view;
            if (generationIndex < 0)
                generationIndex = player.Generations.Count - 1;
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
        trainingOpponent = trainingMode == 2   ? SelectedGeneration.Settings.Clone()
                           : trainingMode == 3 ? InitialBrainSettings()
                                               : null;
        trainingRandom = new System.Random(seed);
        personalitySamples.Clear();
        scoreSamples.Clear();
        personalitySamples.Add(Dqn.Personality(trainer.Weights));
        Array.Clear(rewardTotals, 0, rewardTotals.Length);
        Array.Clear(rivalTotals, 0, rivalTotals.Length);
        if (resumeTraining && SelectedGeneration?.Rivals != null)
            Array.Copy(SelectedGeneration.Rivals, rivalTotals, rivalTotals.Length);
        completedTraining = 0;
        trainingScore = 0;
        trainingClip = null;
        comparing = false;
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
        watchingBaseline = true;
        comparing = false;
        StartBattle(BattleSimulation.Run(setup, enemy, FixedSeed(enemy)), GameCopy.EnemyName(enemy),
                    FixedSeed(enemy), leftSettings: setup);
        speed = 3;
    }

    private void UpdateTraining(bool preparation = false)
    {
        if (!preparation && trainingClip != null && trainingClipTime < Mathf.Min(trainingClip.Duration, 4))
        {
            DisplayTrainingClip(trainingClipTime + Time.unscaledDeltaTime * 3);
            return;
        }
        if (completedTraining == TrainingBattles)
        {
            trainingSetup.Weights = (float[])trainer.Weights.Clone();
            player.Generations.Add(
                new Generation { Settings = trainingSetup.Clone(), Before = personalitySamples[0],
                                 After = personalitySamples[personalitySamples.Count - 1],
                                 Score = trainingScore, Rewards = (int[])rewardCards.Clone(),
                                 Initial = trainingInitial, Scores = scoreSamples.ToArray(),
                                 RewardCounts = (int[])rewardTotals.Clone(),
                                 Rivals = (int[])rivalTotals.Clone() });
            player.Settings = trainingSetup;
            player.Report = null;
            generationIndex = player.Generations.Count - 1;
            trainer = null;
            comparing = true;
            Stage.Hide();
            PersistPlayer();
            return;
        }

        int rival = trainingRandom.Next(trainingRivals.Length);
        if (trainingMode == 1)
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
        for (int i = 0; i < rewardTotals.Length; i++)
            rewardTotals[i] += trainer.Counts[i];
        completedTraining++;
        if (completedTraining == 1 || completedTraining % 12 == 0)
        {
            personalitySamples.Add(Dqn.Personality(trainer.Weights));
            trainingClip = battle;
            trainingClipRival = rival;
            trainingClipTime = trainingClipFrame = 0;
            if (!preparation)
                ShowTrainingClip();
        }
    }

    private void ShowTrainingClip()
    {
        Stage.Show(0, trainingOpponent == null ? trainingClipRival + 1 : 0, player.Outfit, player.Outfit,
                   arena: arena);
        Stage.Display(trainingClip.Frames, 0, false, 0, true);
    }

    private void DisplayTrainingClip(float seconds)
    {
        trainingClipTime = Mathf.Min(seconds, trainingClip.Duration);
        var frames = trainingClip.Frames;
        while (trainingClipFrame + 1 < frames.Count && frames[trainingClipFrame + 1].Time <= trainingClipTime)
            trainingClipFrame++;
        Stage.Display(frames, trainingClipFrame, false, trainingClipTime, false);
    }

    private void Learning()
    {
        if (trainer != null)
        {
            TrainingProgress();
            return;
        }
        if (comparing && SelectedGeneration != null)
        {
            Generations();
            return;
        }
        if (editTrainingRoster)
        {
            TrainingRoster();
            return;
        }
        if (Button(R(497, 28, 200, 73), L.T("lab.save_preset"), slate, 17))
            Go(Page.Presets);
        if (Button(R(707, 28, 223, 73), L.T("dqn.generations"), slate, 20, player.Generations.Count > 0))
        {
            RememberPage();
            comparing = true;
            return;
        }
        bool firstWatch = player.Generations.Count == 0 && !sawBaseline && !capture;
        if (!firstWatch && Button(R(940, 28, 232, 73), L.T("dqn.baseline"), slate, 20))
            WatchBaseline();

        Panel(R(28, 126, 682, 565));
        int active = Array.FindAll(rewardCards, points => points != 0).Length;
        Text(R(48, 139, 642, 53), $"{L.T("dqn.cards")}  {active}/5", 25, white, false, true);
        for (int row = 0; row < 6; row++)
        {
            int card = rewardPage * 6 + row;
            float y = 196 + row * 69;
            int points = rewardCards[card];
            Plate(R(48, y, 642, 61), ink, 9);
            Text(R(61, y, 357, 60), L.T($"dqn.reward{card}"), 22, white);
            bool canChange = points != 0 || active < 5;
            if (Button(R(411, y + 3, 60, 54), "−", slate, 25, canChange && points > -5))
                rewardCards[card]--;
            Text(R(477, y, 123, 61), points.ToString("+0;-0;0"), 24, points < 0 ? coral : gold, true, true);
            if (Button(R(615, y + 3, 60, 54), "+", slate, 25, canChange && points < 5))
                rewardCards[card]++;
        }
        if (Button(R(48, 618, 79, 54), "", enabled: rewardPage > 0, symbol: ButtonIcon.PreviousPage))
            rewardPage--;
        Text(R(136, 620, 466, 50), $"{rewardPage + 1}/4", 21, muted, true, true);
        if (Button(R(609, 618, 79, 54), "", enabled: rewardPage < 3, symbol: ButtonIcon.NextPage))
            rewardPage++;

        Panel(R(732, 126, 440, 565));
        Text(R(752, 139, 400, 53), L.T("dqn.rival"), 25, white, false, true);
        for (int i = 0; i < 4; i++)
        {
            if (Button(R(752, 196 + i * 67, 400, 59), L.T($"dqn.rival{i}"), trainingMode == i ? aqua : slate,
                       22, i != 2 || SelectedGeneration != null))
            {
                if (i == 1)
                    RememberPage();
                trainingMode = i;
                editTrainingRoster = i == 1;
                return;
            }
        }
        Text(R(752, 480, 400, 50), L.T("dqn.initialization"), 22, white, false, true);
        if (Button(R(752, 535, 190, 64), L.T("dqn.random"), resumeTraining ? slate : aqua, 19))
            resumeTraining = false;
        if (Button(R(949, 535, 203, 64), L.T("dqn.resume"), resumeTraining ? aqua : slate, 19,
                   SelectedGeneration != null))
            resumeTraining = true;
        if (SelectedGeneration != null)
            Text(R(752, 617, 400, 46), L.F("dqn.generation", generationIndex + 1), 21, muted, true, true);

        bool ready = DraftValid && (trainingMode != 1 || Array.Exists(trainingRivals, value => value));
        if (Button(R(609, 716, 563, 95), L.T(firstWatch ? "dqn.baseline" : "dqn.start"), orange, 27,
                   firstWatch || ready, ButtonIcon.Play))
        {
            if (firstWatch)
                WatchBaseline();
            else
                StartPractice(player.Generations.Count == 0 ? InitialBrainSeed
                                                            : UnityEngine.Random.Range(1, int.MaxValue));
        }
    }

    private void TrainingRoster()
    {
        Panel(R(28, 126, 1144, 565));
        Text(R(48, 142, 1104, 54), L.T("dqn.rival1"), 27, white, true, true);
        for (int i = 0; i < 10; i++)
        {
            int rival = trainingRosterPage * 10 + i;
            if (Button(R(54 + i % 2 * 551, 210 + i / 2 * 81, 535, 71), GameCopy.EnemyName(rival),
                       trainingRivals[rival] ? aqua : slate, 22))
                trainingRivals[rival] = !trainingRivals[rival];
        }
        if (Button(R(52, 723, 102, 73), "", enabled: trainingRosterPage > 0, symbol: ButtonIcon.PreviousPage))
            trainingRosterPage--;
        if (Button(R(169, 723, 102, 73), "", enabled: trainingRosterPage < 2, symbol: ButtonIcon.NextPage))
            trainingRosterPage++;
        if (Button(R(745, 723, 424, 73), L.T("dqn.done"), gold, 23))
        {
            navigationHistory.Pop();
            editTrainingRoster = false;
        }
    }

    private void TrainingProgress()
    {
        if (trainingClip != null)
        {
            var frame = trainingClip.Frames[trainingClipFrame];
            string rival = trainingOpponent == null ? GameCopy.EnemyName(trainingClipRival)
                                                    : L.T($"dqn.rival{trainingMode}");
            Panel(R(29, 132, 420, 177));
            Text(R(45, 138, 390, 50), rival, 23, aqua, true, true);
            Text(R(45, 191, 390, 50), $"HP {frame.PlayerHp:0} · {frame.EnemyHp:0}", 24, white, true, true);
            Decision judgment = DecisionAt(trainingClip, frame.Time);
            if (judgment != null)
                Text(R(45, 244, 390, 50), L.F("dqn.commentary", AgentActionName((int)judgment.Action)), 22,
                     gold, true, true);
        }
        Panel(R(467, 132, 705, 160));
        int row = 0;
        for (int i = 0; i < rewardCards.Length; i++)
        {
            if (rewardCards[i] == 0)
                continue;
            float x = 480 + row % 3 * 226;
            float y = 143 + row / 3 * 70;
            Text(R(x, y, 218, 39), L.T($"dqn.reward{i}"), 16, white, true, true);
            Text(R(x, y + 38, 218, 27), $"{rewardTotals[i]} × {rewardCards[i]:+0;-0}", 18, gold, true, true);
            row++;
        }

        Panel(R(29, 603, 1143, 215));
        Text(R(52, 615, 775, 44),
             L.F("dqn.progress", completedTraining, TrainingBattles, trainer.Epsilon, trainingScore), 23,
             white, false, true);
        int[] sample = personalitySamples[personalitySamples.Count - 1];
        Text(R(836, 615, 311, 44), PersonalityName(sample), 22, aqua, true, true);
        for (int i = 0; i < sample.Length; i++)
        {
            int axis = i;
            float x = 52 + i % 3 * 366;
            float y = 671 + i / 3 * 62;
            Text(R(x, y, 135, 42), L.T($"dqn.axis{i}"), 17, white);
            Text(R(x + 135, y, 52, 42), sample[i].ToString(), 18, aqua, true, true);
            DrawLearningCurve(R(x + 194, y + 7, 154, 29), personalitySamples.Count,
                              index => personalitySamples[index][axis], 0, 100, aqua);
        }
    }

    private static string PersonalityName(int[] scores)
    {
        int highest = 0;
        for (int i = 1; i < scores.Length; i++)
            if (scores[i] > scores[highest])
                highest = i;
        return L.T($"dqn.type{highest}");
    }

    private void Generations()
    {
        if (Button(R(587, 28, 94, 73), "", enabled: generationIndex > 0, symbol: ButtonIcon.PreviousPage))
            generationIndex--;
        Text(R(689, 28, 292, 73), L.F("dqn.generation", generationIndex + 1), 26, white, true, true);
        if (Button(R(985, 28, 94, 73), "", enabled: generationIndex + 1 < player.Generations.Count,
                   symbol: ButtonIcon.NextPage))
            generationIndex++;
        var generation = SelectedGeneration;
        Panel(R(28, 127, 1144, 561));
        PersonalityTable(R(49, 152, 610, 445), generation.Before, generation.After, L.T("dqn.before"),
                         L.T("dqn.after"));
        Text(R(689, 148, 450, 52), L.F("dqn.score", generation.Score), 24, gold, true, true);
        if (generation.Scores?.Length > 1)
            DrawLearningCurve(R(711, 220, 405, 126), generation.Scores.Length,
                              index => generation.Scores[index], Mathf.Min(0, Mathf.Min(generation.Scores)),
                              Mathf.Max(1, Mathf.Max(generation.Scores)), gold);
        int row = 0;
        for (int i = 0; i < generation.Rewards.Length; i++)
        {
            if (generation.Rewards[i] == 0)
                continue;
            float y = 368 + row * 49;
            Text(R(689, y, 300, 44), L.T($"dqn.reward{i}"), 17, white);
            if (generation.RewardCounts != null)
                Text(R(990, y, 159, 44), $"{generation.RewardCounts[i]} × {generation.Rewards[i]:+0;-0}", 18,
                     gold, true);
            row++;
        }
        bool active = player.Settings.SamePolicy(generation.Settings);
        if (Button(R(28, 709, 222, 100), L.T("dqn.design"), slate, 21))
            Redesign();
        if (Button(R(258, 709, 222, 100), L.T("dqn.resume"), aqua, 18))
        {
            Array.Copy(generation.Rewards, rewardCards, rewardCards.Length);
            resumeTraining = true;
            Redesign();
        }
        if (Button(R(488, 709, 200, 100), L.T(active ? "dqn.saved" : "dqn.use"), slate, 17, !active))
        {
            UseGeneration(generation);
        }
        if (Button(R(697, 709, 224, 100), L.T(active ? "dqn.initialDuel" : "dqn.duel"), orange, 17,
                   !active || generation.Initial != null))
        {
            networkBattle = localSecond = false;
            var rival = active ? generation.Initial : generation.Settings;
            string name = active ? L.T("dqn.before") : L.F("dqn.generation", generationIndex + 1);
            int seed = SoloSeed(enemy);
            StartBattle(BattleSimulation.Run(player.Settings, rival, seed), name, seed,
                        opponentSettings: rival);
        }
        if (Button(R(930, 709, 242, 100), L.T("rl.testBattle"), aqua, 21))
        {
            UseGeneration(generation);
            Go(Page.Enemies);
        }
    }

    private void UseGeneration(Generation generation)
    {
        player.Settings = generation.Settings.Clone();
        player.Report = null;
        Array.Copy(generation.Rewards, rewardCards, rewardCards.Length);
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
        comparing = false;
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
