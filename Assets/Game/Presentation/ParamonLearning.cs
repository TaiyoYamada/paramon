using System;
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
        public int RewardVersion;
        public RewardTraining.Score[] Before, After;

        public bool Usable()
        {
            bool Complete(RewardTraining.Score[] scores) =>
                scores?.Length == RewardTraining.Rivals && Array.TrueForAll(scores, score => score != null);
            return Win >= 0 && Win <= 30 && Win % 5 == 0 && Hit >= 0 && Hit <= 5 && Dodge >= 0 &&
                   Dodge <= 5 && Block >= 0 && Block <= 5 && Healthy >= 0 && Healthy <= 5 && Quick >= 0 &&
                   Quick <= 5 && Win + Hit + Dodge + Block + Healthy + Quick > 0 && Complete(Before) &&
                   Complete(After);
        }
    }

    private RewardTraining training;
    private int winPoints, hitPoints, dodgePoints, blockPoints, healthyPoints, quickPoints;
    private bool comparing, redesigning, showingPolicy;
    private int sampleEpisode, samplePoints;

    private void ResetDraft()
    {
        if (!player.Settings.Trained || player.Report?.Usable() != true)
            player.Report = null;
        winPoints = player.Report?.Win ?? 0;
        hitPoints = player.Report?.Hit ?? 1;
        dodgePoints = player.Report?.Dodge ?? 1;
        blockPoints = player.Report?.Block ?? 0;
        healthyPoints = player.Report?.Healthy ?? 0;
        quickPoints = player.Report?.Quick ?? 0;
        comparing = redesigning = showingPolicy = false;
    }

    private void StartLearning()
    {
        training =
            new RewardTraining(winPoints, hitPoints, dodgePoints, blockPoints, healthyPoints, quickPoints);
        sampleEpisode = samplePoints = 0;
        showingPolicy = false;
        comparing = false;
    }

    // Never train inside OnGUI: the same frame may be drawn more than once.
    // Leaving before evaluation finishes keeps the previous policy and report intact.
    private void AdvanceLearning()
    {
        training.Step();
        // Hold a sample long enough to read instead of flipping portraits every frame.
        if (training.Completed == 1 || training.Completed % 24 == 0)
        {
            sampleEpisode = training.Completed;
            samplePoints = training.LastPoints;
        }
        if (!training.Done)
            return;
        player.Settings = training.Learned.Clone();
        player.Report =
            new TrainingReport { Win = training.Win,     Hit = training.Hit,         Dodge = training.Dodge,
                                 Block = training.Block, Healthy = training.Healthy, Quick = training.Quick,
                                 RewardVersion = 2,      Before = training.Before,   After = training.After };
        training = null;
        comparing = true;
        redesigning = false;
        PersistPlayer();
    }

    private void Learning()
    {
        if (training == null)
        {
            if (comparing)
            {
                if (Button(R(565, 28, 193, 73), showingPolicy ? L.T("rl.result") : L.T("rl.policy"), slate,
                           21))
                    showingPolicy = !showingPolicy;
            }
            else if (Button(R(565, 28, 193, 73), L.T("batch.battle_log"), slate, 21))
                Go(Page.History);
            if (Button(R(769, 28, 195, 73), L.T("lab.save_preset"), slate, 21))
                Go(Page.Presets);
            if (Button(R(975, 28, 197, 73), L.T("homeart.local_play"), slate, 21))
                OpenMultiplayer();
        }
        int step = training != null ? 1 : comparing ? 2 : redesigning ? 3 : 0;
        Phase(0, L.T("rl.design"));
        Phase(1, L.T("rl.learn"));
        Phase(2, L.T("rl.compare"));
        Phase(3, L.T("rl.again"));

        if (training != null)
            TrainingProgress();
        else if (comparing)
            LearningResults();
        else
            RewardDesign();

        void Phase(int index, string label)
        {
            float x = 28 + index * 293;
            bool current = index == step;
            Plate(R(x, 128, 265, 60), current ? gold : ink, 13);
            Text(R(x + 9, 130, 247, 54), $"{index+1}   {label}", 22, current ? ink : white, true, true);
            if (index < 3)
                Text(R(x + 265, 130, 28, 54), "→", 20, muted, true, true);
        }
    }

    private void RewardDesign()
    {
        bool valid = winPoints + hitPoints + dodgePoints + blockPoints + healthyPoints + quickPoints > 0;
        Panel(R(28, 211, 697, 482));
        Text(R(60, 231, 630, 57), valid ? L.T("rl.points") : L.T("rl.need"), 29, valid ? white : coral, false,
             true);
        Row(293, L.T("rl.win"), L.T("rl.winNote"), gold, ref winPoints, 5, 30);
        Row(357, L.T("rl.hit"), L.T("rl.hitNote"), orange, ref hitPoints, 1, 5);
        Row(421, L.T("rl.dodge"), L.T("rl.dodgeNote"), aqua, ref dodgePoints, 1, 5);
        Row(485, L.T("rl.block"), L.T("rl.blockNote"), aqua, ref blockPoints, 1, 5);
        Row(549, L.T("rl.healthy"), L.T("rl.healthyNote"), gold, ref healthyPoints, 1, 5);
        Row(613, L.T("rl.quick"), L.T("rl.quickNote"), gold, ref quickPoints, 1, 5);
        Panel(R(744, 211, 428, 482));
        Text(R(766, 230, 384, 47), L.T("rl.rivals"), 25, aqua, true, true);
        for (int i = 0; i < 2; i++)
        {
            int model = RewardTraining.Opponent(i);
            float x = 765 + i * 196;
            Portrait(R(x + 27, 280, 130, 131), model + 1);
            Text(R(x, 407, 183, 44), GameCopy.EnemyName(model), 20, white, true, true);
        }
        Plate(R(768, 465, 380, 107), ink, 15);
        Portrait(R(774, 469, 94, 94), RewardTraining.Opponent(2) + 1);
        Text(R(871, 473, 265, 38), L.T("rl.holdout"), 19, gold, true, true);
        Text(R(871, 513, 265, 41), GameCopy.EnemyName(RewardTraining.Opponent(2)), 24, white, true, true);
        Text(R(769, 580, 378, 47), L.T("rl.goal"), 21, white, true, true);
        Text(R(769, 629, 378, 37), L.T("rl.reset"), 19, muted, true);
        if (player.Report != null && Button(R(28, 721, 258, 91), L.T("rl.result"), slate, 23))
            comparing = true;
        float left = player.Report == null ? 28 : 303;
        if (Button(R(left, 721, 586 - left, 91), L.T("homeart.practice"), slate, 24))
            Go(Page.Enemies);
        if (Button(R(604, 710, 568, 108), L.T("rl.start"), orange, 31, valid, ButtonIcon.Play))
            StartLearning();

        void Row(float y, string label, string note, Color color, ref int points, int unit, int limit)
        {
            Plate(R(52, y, 649, 59), ink, 11);
            Text(R(69, y, 184, 59), label, 23, color, false, true);
            Text(R(256, y, 202, 59), note, 17, muted);
            if (Button(R(462, y + 2, 60, 55), "−", slate, 25, points > 0))
                points -= unit;
            Text(R(527, y, 99, 59), $"+{points} pt", 24, white, true, true);
            if (Button(R(628, y + 2, 60, 55), "+", color, 25, points < limit))
                points += unit;
        }
    }

    private void TrainingProgress()
    {
        bool testing = training.Completed == RewardTraining.Episodes;
        int n = testing ? training.Evaluated : training.Completed;
        int total = testing ? RewardTraining.EvaluationCount : RewardTraining.Episodes;
        int opponent = RewardTraining.Opponent(testing ? n / RewardTraining.Rounds
                                                       : Mathf.Max(0, sampleEpisode - 1) % 2);
        Panel(R(117, 225, 966, 469));
        Text(R(148, 248, 904, 58), testing ? L.T("rl.test") : L.T("rl.trial"), 31, white, true, true);
        Head(R(325, 329, 142, 142), player.Outfit);
        Text(R(485, 342, 230, 109), "VS", 56, gold, true, true);
        Portrait(R(727, 310, 180, 180), opponent + 1);
        Text(R(174, 488, 852, 61), $"{n} / {total}", 35, aqua, true, true);
        Gauge(R(198, 561, 804, 25), n, total, aqua, ink);
        Text(R(174, 601, 852, 54),
             testing  ? L.T("rl.testNote")
             : n == 0 ? ""
                      : $"{L.T("rl.last")}  #{sampleEpisode}    +{samplePoints} pt",
             23, white, true, true);
        if (Button(R(433, 723, 334, 88), L.T("rl.cancel"), slate, 24))
            training = null;
    }

    private void LearningResults()
    {
        TrainingReport report = player.Report;
        Panel(R(28, 211, 1144, 479));
        if (showingPolicy)
            PolicyTable(R(54, 232, 1092, 394), player.Settings, null, L.T("rl.policy"), "");
        else
        {
            Text(R(57, 230, 396, 61), L.T("rl.beforeAfter"), 30, white, false, true);
            if (report.RewardVersion == 0)
                Text(R(456, 233, 687, 53), L.T("rl.oldReward"), 19, muted, true, true);
            else
            {
                Text(
                    R(456, 224, 687, 35),
                    $"{L.T("rl.win")} +{report.Win}   {L.T("rl.hit")} +{report.Hit}   {L.T("rl.dodge")} +{report.Dodge}",
                    18, gold, true, true);
                Text(
                    R(456, 258, 687, 34),
                    $"{L.T("rl.block")} +{report.Block}   {L.T("rl.healthy")} +{report.Healthy}   {L.T("rl.quick")} +{report.Quick}",
                    18, gold, true, true);
            }
            Text(R(58, 295, 255, 40), L.T("rl.testNote"), 17, muted, true);
            Label(0, L.T("rl.wins"));
            Label(1, L.T("rl.hits"));
            Label(2, L.T("rl.dodges"));
            Label(3, L.T("rl.blocks"));
            Label(4, L.T("rl.healthyMetric"));
            Label(5, L.T("rl.quickMetric"));
            Label(6, L.T("rl.total"));
            bool tradeoff = false;
            for (int i = 0; i < RewardTraining.Rivals; i++)
            {
                var a = report.Before[i];
                var b = report.After[i];
                float y = 342 + i * 89;
                bool fresh = i == RewardTraining.Rivals - 1;
                tradeoff |= b.Points > a.Points && b.Wins <= a.Wins;
                Plate(R(54, y, 1092, 81), ink, 14);
                Portrait(R(64, y + 3, 73, 73), RewardTraining.Opponent(i) + 1);
                if (fresh)
                    Text(R(148, y + 1, 165, 32), L.T("rl.holdout"), 16, gold, false, true);
                Text(R(148, y + (fresh ? 30 : 11), 165, fresh ? 43 : 58),
                     GameCopy.EnemyName(RewardTraining.Opponent(i)), 21, white, false, true);
                Values(0, a.Wins, b.Wins, y);
                Values(1, a.Hits, b.Hits, y);
                Values(2, a.Dodges, b.Dodges, y);
                if (report.RewardVersion == 0)
                    Text(R(673, y, 351, 81), "—", 20, muted, true, true);
                else
                {
                    Values(3, a.Blocks, b.Blocks, y);
                    Values(4, a.Healthy, b.Healthy, y);
                    Values(5, a.Quick, b.Quick, y);
                }
                Values(6, a.Points, b.Points, y);
            }
            Text(R(54, 608, 1092, 37), tradeoff ? L.T("rl.trade") : L.T("rl.hint"), 22, gold, true, true);
            if (report.RewardVersion != 0)
                Text(R(54, 643, 1092, 29), L.T("rl.capped"), 17, muted, true, true);
        }
        if (showingPolicy || report.RewardVersion == 0)
            Text(R(54, 645, 1092, 31), L.T("rl.saved"), 17, muted, true);
        if (Button(R(28, 717, 552, 96), L.T("rl.change"), aqua, 28))
        {
            Redesign();
        }
        if (Button(R(601, 717, 571, 96), L.T("homeart.practice"), orange, 29, true, ButtonIcon.Play))
            Go(Page.Enemies);

        void Label(int column, string label) =>
            Text(R(320 + column * 117, 293, 117, 43), label, 17, aqua, true, true);
        void Values(int column, int before, int after, float y)
        {
            float x = 320 + column * 117;
            Text(R(x, y, 41, 81), before.ToString(), 18, muted, true);
            Text(R(x + 41, y, 29, 81), "→", 16, slate, true, true);
            Text(R(x + 70, y, 46, 81), after.ToString(), 21,
                 after > before   ? aqua
                 : after < before ? coral
                                  : white,
                 true, true);
        }
    }

    private void Redesign()
    {
        comparing = showingPolicy = false;
        redesigning = true;
    }

    private void PolicyTable(Rect area, BattleSettings first, BattleSettings second, string left,
                             string right, bool reversed = false)
    {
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
