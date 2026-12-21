using System;
using System.Linq;
using Paramon.Battle;
using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private float motionStart;
    private Action roomPicture;
    private bool captureKeys;

    private void PrepareCapture()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-paramonPage");
        string requestedPage = index >= 0 && index + 1 < args.Length
                                   ? args[index + 1]
                                   : Environment.GetEnvironmentVariable("PARAMON_CAPTURE_PAGE");
        if (string.IsNullOrEmpty(requestedPage))
            return;

        capture = true;
        player = new Player();
        notebook = new Notebook();
        ResetDraft();
        playerName = player.Name;
        enemy = 1;
        bool inspect = requestedPage.StartsWith("Inspect");
        if ((inspect || requestedPage.StartsWith("Clothes")) &&
            int.TryParse(requestedPage.Substring(7), out int slot) && slot >= 1 &&
            slot <= GameCopy.Slots.Length)
        {
            dressSlot = slot - 1;
            if (!inspect || slot != 2)
                player.Outfit = new[] { 2, 2, 2, 2, 2, 2 };
            Go(Page.Dress);
            if (inspect)
                Stage.InspectOutfit(dressSlot);
            return;
        }
        if (requestedPage.StartsWith("Duel") && int.TryParse(requestedPage.Substring(4), out int duel) &&
            duel >= 1 && duel <= GameCopy.Models.Length)
        {
            enemy = duel - 1;
            arena = enemy % GameCopy.Arenas.Length;
            StartSolo(FixedSeed(enemy));
            motionStart = -OpeningDuration;
            if (Array.IndexOf(args, "-paramonFrames") < 0)
            {
                OpeningAge = .45f;
                Stage.LineUp(OpeningAge / OpeningDuration);
                return;
            }
            // 対戦時間が違っても、結果を読み始めるところまで同じ長さで残す。
            Capture.FrameLimit =
                Mathf.CeilToInt((OpeningDuration + result.Duration + FinishDuration + 2f) * 60);
            return;
        }
        if (requestedPage.StartsWith("Attack") && int.TryParse(requestedPage.Substring(6), out int attack) &&
            attack >= 1 && attack <= GameCopy.Models.Length)
        {
            enemy = attack - 1;
            CaptureBattle("Attack");
            return;
        }
        if (requestedPage.StartsWith("Move") && int.TryParse(requestedPage.Substring(4), out int move) &&
            move >= 1 && move <= GameCopy.Models.Length)
        {
            enemy = move - 1;
            Go(Page.Enemies);
            PlayMovePreview();
            return;
        }
        if (requestedPage.StartsWith("Showcase") && int.TryParse(requestedPage.Substring(8), out int view) &&
            view >= 1 && view <= GameCopy.Models.Length)
        {
            enemy = view - 1;
            arena = enemy % GameCopy.Arenas.Length;
            Go(Page.Showcase);
            return;
        }
        if (requestedPage.StartsWith("Model") && int.TryParse(requestedPage.Substring(5), out int model) &&
            model >= 1 && model <= GameCopy.Models.Length)
        {
            enemy = model - 1;
            Go(Page.Enemies);
            return;
        }
        if (requestedPage == "Near" || requestedPage == "Far" || requestedPage == "Dodge")
        {
            setting = requestedPage == "Dodge" ? 5 : 0;
            RememberAdjustment();
            player.Settings.SetStep(setting, requestedPage == "Near" ? 0 : 9);
            Go(Page.Settings);
            return;
        }
        if (requestedPage.StartsWith("Setting") && int.TryParse(requestedPage.Substring(7), out int row) &&
            row >= 1 && row <= GameCopy.Settings.Length)
        {
            setting = row - 1;
            Go(Page.Settings);
            return;
        }
        switch (requestedPage)
        {
        case "Options":
            Go(Page.Options);
            break;
        case "Privacy":
            Go(Page.Privacy);
            break;
        case "Terms":
            Go(Page.Terms);
            break;
        case "Keycaps":
            captureKeys = true;
            Go(Page.Options);
            break;
        case "Home":
            Go(Page.Home);
            break;
        case "Plain":
            player.Outfit = new int[6];
            Go(Page.Dress);
            break;
        case "DressLeft":
        case "DressRight":
        case "Dress":
            player.Outfit = new[] { 1, 1, 1, 1, 1, 1 };
            Go(Page.Dress);
            if (requestedPage != "Dress")
                Stage.Turn(requestedPage == "DressLeft" ? 90 : -90);
            break;
        case "EvadeFirst":
        case "DodgeCost":
            setting = requestedPage == "DodgeCost" ? 5 : 4;
            player.Settings.SetStep(5, 8);
            Go(Page.Settings);
            break;
        case "TrainingRoster":
            Go(Page.Learning);
            editTrainingRoster = true;
            rosterDraft[0] = rosterDraft[2] = rosterDraft[8] = true;
            break;
        case "Settings":
        case "Learning":
        case "LearningProgress":
        case "LearningResults":
        case "LearningPolicy":
        case "LearningRedesign":
            Go(Page.Learning);
            int[] sampleRewards = { 3, -1, 2, 1, -2, -1 };
            sampleRewards.CopyTo(rewardCards, 0);
            if (requestedPage == "LearningProgress")
            {
                StartPractice(InitialBrainSeed);
                while (completedTraining < 24)
                    UpdateTraining(preparation: true);
                ShowTrainingClip();
                motionStart = trainingClipTime + 1.5f;
                DisplayTrainingClip(motionStart);
            }
            else if (requestedPage == "LearningResults" || requestedPage == "LearningPolicy" ||
                     requestedPage == "LearningRedesign")
            {
                CaptureGeneration();
                generationDetails = requestedPage == "LearningPolicy";
                if (requestedPage == "LearningRedesign")
                    Redesign();
            }
            break;
        case "HomePersonality":
            CaptureGeneration();
            Go(Page.Home);
            break;
        case "DqnHistory":
            CaptureGeneration();
            StartSolo(FixedSeed(enemy));
            SaveResult();
            rewardCards[(int)RewardEvent.Block] = 4;
            CaptureGeneration();
            StartSolo(FixedSeed(enemy));
            SaveResult();
            Go(Page.History);
            break;
        case "DqnBattle":
        case "DqnReplay":
            CaptureGeneration();
            StartSolo(FixedSeed(enemy));
            int tick = result.Decisions[result.Decisions.Count / 2].Tick;
            if (requestedPage == "DqnBattle")
            {
                frameIndex = tick;
                elapsed = result.Frames[tick].Time;
                Stage.Display(result.Frames, tick, localSecond, elapsed, true);
                motionStart = elapsed;
            }
            else
            {
                Go(Page.Result);
                Go(Page.Replay);
                SeekReplay(tick);
                motionStart = replayTime;
            }
            Stage.DecisionPanel = true;
            break;
        case "BattleMode":
            Go(Page.BattleMode);
            break;
        case "Flow":
            arena = 2;
            Go(Page.Enemies);
            break;
        case "Enemies":
            Go(Page.Enemies);
            break;
        case "FinishWin":
        case "FinishLoss":
        case "FullWin":
        case "Win":
            bool wantWin = requestedPage != "FinishLoss";
            enemy = Enumerable.Range(0, BattleSimulation.Enemies.Count)
                        .First(opponent =>
                               {
                                   var match =
                                       BattleSimulation.Run(player.Settings, opponent, FixedSeed(opponent));
                                   return !match.Draw && match.Won == wantWin;
                               });
            StartSolo(FixedSeed(enemy));
            if (requestedPage == "Win")
                Go(Page.Result);
            else
                motionStart = requestedPage == "FullWin" ? -OpeningDuration : result.Duration - .6f;
            break;
        case "Full":
            StartSolo(23088);
            motionStart = -OpeningDuration;
            break;
        case "Opening":
            StartSolo(23088);
            OpeningAge = .45f;
            Stage.LineUp(OpeningAge / OpeningDuration);
            motionStart = -OpeningDuration;
            break;
        case "Fire":
        case "Ice":
        case "Lightning":
            enemy = 0;
            player.Settings.SetStep(0, 9);
            player.Settings.SetStep(1, requestedPage == "Fire" ? 3 : requestedPage == "Ice" ? 4 : 5);
            CaptureBattle(requestedPage);
            break;
        case "Melee":
            player.Settings.SetStep(0, 0);
            CaptureBattle(requestedPage);
            break;
        case "Evading":
            player.Settings.SetStep(5, 8);
            CaptureBattle(requestedPage);
            break;
        case "SkipConfirm":
            CaptureBattle("Battle");
            battlePlayback.RequestSkip(true, elapsed, finishing);
            break;
        case "Battle2x":
        case "Battle3x":
            CaptureBattle("Battle");
            speed = requestedPage == "Battle2x" ? 2 : 3;
            break;
        case "Battle":
        case "Ruins":
        case "Falls":
        case "Impact":
        case "Guard":
        case "Heal":
        case "Charge":
        case "Refill":
        case "Salvo":
            if (requestedPage == "Salvo")
            {
                // 離れて戦う相手に、次の弾が出るまで最初の弾が残る速さで撃つ。
                enemy = 5;
                player.Settings.SetStep(0, 9);
                player.Settings.SetStep(1, 0);
            }
            else if (requestedPage == "Ruins")
            {
                arena = 1;
                enemy = 15;
            }
            else if (requestedPage == "Falls")
            {
                arena = 2;
                enemy = 6;
            }
            CaptureBattle(requestedPage);
            break;
        case "ReplayRest":
        case "ReplayAfter":
        case "ReplayLast":
        case "Replay":
            StartSolo(23088);
            Go(Page.Result);
            Go(Page.Replay);
            if (requestedPage == "Replay" || requestedPage == "ReplayAfter")
            {
                SeekReplay(result.Frames.Count / 2);
                JumpReplay(1);
                if (requestedPage == "ReplayAfter")
                    SeekReplay(replayIndex + 1);
            }
            else if (requestedPage == "ReplayLast")
                SeekReplay(result.Frames.Count - 1);
            motionStart = replayTime;
            break;
        case "ReplayHeal":
        case "ReplayOther":
        case "ReplayBoth":
        case "ReplayMoving":
            CaptureReplay(requestedPage, Array.IndexOf(args, "-paramonFrames") >= 0);
            break;
        case "RandomResult":
            randomSeed = true;
            StartSolo(37526);
            Go(Page.Result);
            break;
        case "Result":
            StartSolo(23088);
            Go(Page.Result);
            break;
        case "FromHistory":
        case "OtherEnemy":
        case "OtherSeed":
        case "FromHistoryResult":
        case "FromHistoryCompare":
            enemy = 9;
            StartSolo(FixedSeed(enemy));
            SaveResult();
            enemy = 0;
            StartSolo(FixedSeed(enemy));
            SaveResult();
            LoadSettings(notebook.Entries[1].Settings, 1);
            player.Settings.SetStep(2, 6);
            enemy = requestedPage == "OtherEnemy" ? 0 : 9;
            randomSeed = requestedPage == "OtherSeed";
            if (requestedPage == "FromHistoryResult" || requestedPage == "FromHistoryCompare")
            {
                StartSolo(FixedSeed(enemy));
                Go(Page.Result);
                if (requestedPage == "FromHistoryCompare")
                {
                    secondRecord = ComparisonIndex;
                    historyChangesOnly = true;
                    Go(Page.History);
                }
            }
            else
                Go(Page.Enemies);
            break;
        case "BeforeMove":
        case "AfterMove":
            StartSolo(FixedSeed(enemy));
            Go(Page.Result);
            resultMetric = 5;
            Go(Page.Settings);
            RememberAdjustment();
            player.Settings.SetStep(setting, 8);
            if (requestedPage == "BeforeMove")
                previousPreview = beforeAdjustment;
            Stage.Preview(setting, previousPreview ?? player.Settings);
            break;
        case "RecordDiff":
            StartSolo(23088);
            SaveResult();
            LoadSettings(latest.Settings, notebook.Entries.Count);
            player.Settings.SetStep(2, 6);
            setting = 1;
            RememberAdjustment();
            player.Settings.SetStep(setting, 7);
            Stage.Preview(setting, player.Settings);
            break;
        case "Repeat":
        case "RepeatWin":
        case "RepeatRandom":
        case "RepeatOther":
        case "SameValues":
        case "Timeline":
        case "TimelineAfter":
        case "TimelineSame":
        case "TimelineHeal":
        case "OneChange":
        case "FourChanges":
        case "FiveChanges":
        case "TenChanges":
        case "ChangesLarge":
        case "Reversed":
        case "ThreeChanges":
        case "AllValues":
        case "Expanded":
        case "Changes":
        case "Analysis":
        case "History":
            if (requestedPage == "RepeatWin")
                enemy =
                    Enumerable.Range(0, BattleSimulation.Enemies.Count)
                        .First(opponent =>
                                   BattleSimulation.Run(player.Settings, opponent, FixedSeed(opponent)).Won);
            if (requestedPage is "TimelineSame" or "TimelineHeal")
            {
                bool needHeal = requestedPage == "TimelineHeal";
                enemy = Enumerable.Range(0, BattleSimulation.Enemies.Count)
                            .First(opponent =>
                                   {
                                       var battle = BattleSimulation.Run(player.Settings, opponent,
                                                                         FixedSeed(opponent));
                                       return battle.Frames.Any(frame => frame.PlayerAction ==
                                                                         BattleAction.Heal) == needHeal;
                                   });
            }
            StartSolo(SoloSeed(enemy));
            SaveResult();
            if (requestedPage == "RepeatOther")
                enemy = 6;
            randomSeed = requestedPage == "SameValues" || requestedPage == "RepeatRandom";
            int differences = requestedPage switch { "SameValues" or "RepeatRandom" or "RepeatWin" => 0,
                                                     "OneChange" or "Timeline" or "TimelineAfter" or
                                                     "TimelineSame" or "TimelineHeal" => 1,
                                                     "ThreeChanges" => 3,
                                                     "FourChanges" => 4,
                                                     "FiveChanges" => 5,
                                                     "TenChanges" => 10,
                                                     _ => 2 };
            if (requestedPage == "TimelineHeal" || requestedPage == "TimelineSame")
                player.Settings.SetStep(7, 0);
            else if (differences >= 3)
            {
                for (int i = 0; i < differences; i++)
                    player.Settings.SetStep(i, (player.Settings.GetStep(i) + 3) % BattleSettings.StepCount);
            }
            else if (differences > 0)
            {
                player.Settings.SetStep(1, 1);
                if (differences == 2)
                    player.Settings.SetStep(2, 4);
            }
            StartSolo(randomSeed ? 37526 : SoloSeed(enemy));
            SaveResult();
            if (requestedPage.StartsWith("Repeat"))
            {
                if (requestedPage == "Repeat")
                    resultMetric = 4;
                Go(Page.Result);
                break;
            }
            if (requestedPage.StartsWith("Timeline"))
            {
                OpenTimeline(requestedPage is "TimelineSame" or "TimelineHeal" ? 7 : 1);
                if (requestedPage == "TimelineAfter")
                    timelineTick = timeline.LastIndex;
                break;
            }
            if (requestedPage == "Reversed")
            {
                firstRecord = 1;
                secondRecord = 0;
            }
            largeSettings = requestedPage == "Expanded" || requestedPage == "ChangesLarge";
            historyChangesOnly = requestedPage != "AllValues" && requestedPage != "Expanded";
            Go(Page.History);
            break;
        case "PresetEmpty":
            Go(Page.Presets);
            break;
        case "PresetFull":
        case "PresetDelete":
        case "PresetPage":
        case "PresetConfirm":
            for (int i = 0; i < PresetLimit; i++)
            {
                var settings = player.Settings.Clone();
                settings.SetStep(i % GameCopy.Settings.Length, i / 2 % 10);
                settings.SetStep(2, (i + 3) % 10);
                player.Presets.Add(
                    new Preset { Name = L.F("capturepage.challenge", i + 1), Settings = settings });
            }
            presetIndex = PresetLimit - 1;
            presetOffset = presetIndex / PresetsPerPage * PresetsPerPage;
            presetName = L.T("capturepage.best_matchup");
            Go(Page.Presets);
            if (requestedPage == "PresetConfirm")
                pendingPresetAction = PresetAction.Overwrite;
            if (requestedPage == "PresetDelete")
                pendingPresetAction = PresetAction.Delete;
            if (requestedPage == "PresetPage")
            {
                presetIndex = 0;
                presetOffset = 0;
                presetName = player.Presets[0].Name;
            }
            break;
        case "Presets":
            player.Presets.Add(
                new Preset { Name = L.T("capturepage.guard_early"), Settings = player.Settings.Clone() });
            player.Settings.SetStep(4, 9);
            player.Settings.SetStep(6, 2);
            presetName = player.Presets[0].Name;
            presetIndex = 0;
            Go(Page.Presets);
            break;
        case "Batch":
        case "BatchResult":
        case "BatchSeveral":
        case "BatchAll":
        case "BatchChanged":
        case "BatchUnchanged":
        case "BatchHistory":
        case "BatchHealth":
            batchEnemies[0] = true;
            batchEnemies[1] = true;
            batchEnemies[17] = true;
            batchEnemies[28] = true;
            if (requestedPage == "Batch")
                Go(Page.Batch);
            else
            {
                if (requestedPage is "BatchAll" or "BatchHealth" or "BatchChanged" or "BatchUnchanged")
                    Array.Fill(batchEnemies, true);
                RunBatch();
                if (requestedPage != "BatchUnchanged")
                    player.Settings.SetStep(1, 2);
                if (requestedPage == "BatchSeveral")
                    player.Settings.SetStep(0, 1);
                RunBatch();
                batchChangedOnly = requestedPage is "BatchChanged" or("BatchUnchan" + "ged");
                if (requestedPage == "BatchHistory")
                    OpenBatchHistory();
                if (requestedPage == "BatchHealth")
                    batchMetric = 1;
            }
            break;
        case "RoomList":
        case "RoomEmpty":
            OpenMultiplayer();
            Room[] rooms = requestedPage == "RoomEmpty"
                               ? Array.Empty<Room>()
                               : new[] { new Room("1", L.T("capturepage.room")),
                                         new Room("2", L.T("capturepage.room_2027")),
                                         new Room("3", L.T("capturepage.room_2418")),
                                         new Room("4", L.T("capturepage.room_6845")),
                                         new Room("5", L.T("capturepage.room_9713")) };
            roomPicture = () =>
            {
                LobbyRooms(rooms);
                LobbyExit();
            };
            break;
        case "RoomWaiting":
        case "RoomPaired":
        case "RoomJoined":
            OpenMultiplayer();
            activeRoomName = L.T("capturepage.room_2027");
            playerName = L.T("capturepage.hinata");
            player.Name = playerName;
            peer = new MatchProfile { Outfit = new[] { 2, 1, 2, 2, 2, 1 } };
            peerReady = requestedPage != "RoomWaiting";
            UpdateRoomModels(peerReady ? SessionState.Connected : SessionState.Hosting);
            roomPicture = () =>
            {
                LobbyPair(peerReady ? SessionState.Connected : SessionState.Hosting,
                          requestedPage != "RoomJoined", L.T("capturepage.tsubasa"));
                LobbyExit();
            };
            break;
        case "RoomFailure":
            OpenMultiplayer();
            roomName = L.T("capturepage.room_2027");
            lobbyNameSuggested = true;
            lobbyNamesAtEntry = (playerName, roomName);
            roomPicture = () => LobbySetup(SessionState.Disconnected);
            break;
        case "Multiplayer":
            OpenMultiplayer();
            break;
        }
    }

    private void Keycaps()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Panel(R(27, 35, 1146, 776));
        Color[] colors = { slate, orange, white, aqua, gold, coral, slate };
        for (int row = 0; row < colors.Length; row++)
        {
            float y = 56 + row * 104;
            for (int press = 0; press <= 1; press++)
            {
                float x = 56 + press * 550;
                bool down = press == 1;
                Key(R(x, y, 86, 86), colors[row], down, row < 6);
                Key(R(x + 107, y, 124, 86), colors[row], down, row < 6);
                Key(R(x + 250, y, 277, 86), colors[row], down, row < 6);
            }
        }
    }

    private void CaptureGeneration()
    {
        StartPractice(InitialBrainSeed);
        while (trainer != null)
            UpdateTraining(preparation: true);
    }

    private void CaptureReplay(string moment, bool motion)
    {
        // 固有技の違いで、同じ相手では両者のHPが同時に減る瞬間がないことがある。
        int count = GameCopy.Models.Length;
        for (int attempt = 0; attempt < count * 5; attempt++)
        {
            int opponent = (enemy + attempt) % count;
            int seed = FixedSeed(opponent) + attempt / count;
            var sample = BattleSimulation.Run(player.Settings, opponent, seed);
            for (int i = 1; i < sample.Frames.Count; i++)
            {
                var frame = sample.Frames[i];
                var previous = sample.Frames[i - 1];
                bool visible =
                    moment switch { "ReplayHeal" => frame.PlayerHp > previous.PlayerHp,
                                    "ReplayOther" => frame.EnemyHp > previous.EnemyHp,
                                    "ReplayBoth" => frame.PlayerHit && frame.EnemyHit &&
                                                    frame.PlayerHp < previous.PlayerHp &&
                                                    frame.EnemyHp < previous.EnemyHp,
                                    "ReplayMoving" => frame.PlayerHit && (frame.PlayerX != previous.PlayerX ||
                                                                          frame.PlayerZ != previous.PlayerZ),
                                    _ => false };
                if (!visible)
                    continue;
                enemy = opponent;
                StartBattle(sample, GameCopy.EnemyName(enemy), seed);
                Go(Page.Result);
                Go(Page.Replay);
                SeekReplay(motion ? Mathf.Max(0, i - 5) : i);
                motionStart = replayTime;
                return;
            }
        }
        throw new InvalidOperationException($"No matching frame for {moment}");
    }

    private void CaptureBattle(string moment)
    {
        for (int offset = 0; offset < 50; offset++)
        {
            int seed = FixedSeed(enemy) + offset;
            var battle = BattleSimulation.Run(player.Settings, enemy, seed);
            for (int i = 2; i < battle.Frames.Count; i++)
            {
                var frame = battle.Frames[i];
                var before = battle.Frames[i - 2];
                bool visible = moment switch {
                    "Attack" => frame.EnemyAttacks.Any(move => move.Phase == BattleAttackPhase.Active) &&
                                (i + 2 >= battle.Frames.Count ||
                                 !battle.Frames[i + 2].EnemyAttacks.Any(move => move.Phase ==
                                                                                BattleAttackPhase.Active) ||
                                 before.EnemyAttacks.Any(move => move.Phase == BattleAttackPhase.Active)),
                    "Fire" or "Ice" or "Lightning" =>
                        frame.PlayerAction == BattleAction.Attack &&
                        before.PlayerAction == BattleAction.Attack &&
                        frame.Projectiles.Any(shot =>
                                                  shot.PlayerOwned && shot.Element == frame.PlayerElement),
                    "Melee" => frame.PlayerAction == BattleAction.Melee &&
                               battle.Frames[i - 1].PlayerAction != BattleAction.Melee,
                    "Evading" => frame.PlayerAction == BattleAction.Dodge,
                    // ガードでダメージが減った瞬間は「ガード」の見本と重なる。
                    "Impact" => frame.PlayerHit && frame.PlayerAction != BattleAction.Guard ||
                                frame.EnemyHit && frame.EnemyAction != BattleAction.Guard,
                    "Guard" =>
                        frame.PlayerAction == BattleAction.Guard && before.PlayerAction == BattleAction.Guard,
                    "Heal" =>
                        frame.PlayerAction == BattleAction.Heal && before.PlayerAction == BattleAction.Heal,
                    "Charge" => i >= 4 && frame.PlayerAction == BattleAction.Charge &&
                                battle.Frames[i - 4].PlayerAction == BattleAction.Charge,
                    "Refill" => frame.PlayerAction == BattleAction.Refill &&
                                before.PlayerAction == BattleAction.Refill,
                    "Salvo" => frame.Projectiles.Count >= 2,
                    _ => frame.Time >= 2.5f && frame.Projectiles.Count > 0
                };
                if (!visible)
                    continue;
                StartBattle(battle, GameCopy.EnemyName(enemy), seed);
                frameIndex = i;
                elapsed = frame.Time + .06f;
                motionStart = Mathf.Max(0, frame.Time - .65f);
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-paramonFrames") >= 0)
                {
                    elapsed = motionStart;
                    while (frameIndex > 0 && result.Frames[frameIndex].Time > elapsed)
                        frameIndex--;
                }
                Stage.Display(result.Frames, frameIndex, false, elapsed, true);
                Debug.Log($"Capture {moment} enemy={enemy} seed={seed} t={elapsed:F2}");
                return;
            }
        }
        throw new InvalidOperationException($"No matching frame for {moment}");
    }
}
}
