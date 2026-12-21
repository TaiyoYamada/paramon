using System;
using System.Collections.Generic;
using Paramon.Battle;
using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame : MonoBehaviour
{
    private enum Page
    {
        Home,
        Options,
        Terms,
        Privacy,
        Dress,
        Settings,
        Learning,
        BattleMode,
        Enemies,
        Showcase,
        Battle,
        Replay,
        Result,
        History,
        Timeline,
        Multiplayer,
        Presets,
        Batch,
        BatchResult
    }

    [Serializable]
    private sealed class Player
    {
        public string Name = L.T("game.player");
        public BattleSettings Settings = BattleSettings.Default();
        public int Version;
        public int[] Outfit = { 1, 0, 0, 0, 0, 2 };
        public TrainingReport Report;
        public List<Generation> Generations = new List<Generation>();
        public List<Preset> Presets = new List<Preset>();
    }

    [Serializable]
    private sealed class Preset
    {
        public TrainingReport Report;
        public string Name;
        public BattleSettings Settings;
    }

    [Serializable]
    private sealed class Record
    {
        public int Version;
        public int Rules;
        public string Date;
        public string Opponent;
        public string DisplayName => HasOpponentSettings  ? L.T("grow.previous")
                                     : CurrentEnemy(this) ? GameCopy.EnemyName(Enemy)
                                                          : Opponent;
        public bool Multiplayer;
        public int Enemy;
        public int Seed;
        public int Outcome;
        public float Time;
        public float PlayerHp;
        public float OpponentHp;
        public BattleSettings Settings;
        public BattleSettings OpponentSettings;
        public bool HasOpponentSettings;
        public int Arena;
        public float[] Metrics;
        public bool NoIncomingAttacks;
        public LegacySettings Legacy;

        // 旧記録には回避の母数がないので、保存されていた率をそのまま残す。
        public bool HasSample(int metric) => Metrics?.Length == GameCopy.Metrics.Length &&
                                             (metric != 4 || Metrics[3] > 0) &&
                                             (metric != 5 || !NoIncomingAttacks);
        public string Batch;
    }

    [Serializable]
    private sealed class Notebook
    {
        public List<Record> Entries = new List<Record>();
    }

    private const string PlayerKey = "Paramon.Player.v1";
    private const string HistoryKey = "Paramon.Notebook.v1";
    private readonly Color ink = new Color32(10, 21, 38, 255);
    private readonly Color white = new Color32(248, 251, 255, 255);
    private readonly Color muted = new Color32(191, 214, 235, 255);
    private readonly Color slate = new Color32(44, 71, 105, 255);
    private readonly Color orange = new Color32(255, 153, 65, 255);
    private readonly Color gold = new Color32(255, 211, 68, 255);
    private readonly Color coral = new Color32(255, 137, 124, 255);

    private readonly Color aqua = new Color32(89, 244, 223, 255);
    private Page page;
    private readonly Stack<(Page Page, Action Restore)> navigationHistory = new();
    private Page returnFromHistory => navigationHistory.TryPeek(out var previous) ? previous.Page : Page.Home;
    private Player player;
    private MatchProfile peer;
    private Notebook notebook;
    private BattleResult result;
    private Record latest;
    private int[] recordedPeerOutfit;
    private LocalMultiplayer multiplayer;
    private SessionState previousSessionState;
    private bool networkBattle;
    private bool localSecond;
    private bool peerReady;
    private bool saved;
    // 履歴は先頭に追加するので、対戦をまたぐ参照は末尾から数えた画面の記録番号で持つ。
    private Record ReferenceRecord =>
        referenceNumber == 0 ? null : notebook.Entries[notebook.Entries.Count - referenceNumber];
    private int resultReferenceNumber;
    private int ComparisonIndex => resultReferenceNumber > 0? notebook.Entries.Count -
                                                               resultReferenceNumber
        : notebook.Entries.IndexOf(latest) + 1;
    private static bool CurrentEnemy(Record record) =>
        record != null && record.Version == ProfileVersion && !record.Multiplayer &&
        !record.HasOpponentSettings && record.Rules == BattleSimulation.RulesVersion
        && record.Enemy >= 0 && record.Enemy < GameCopy.Models.Length;
    private bool ShowResultComparison =>
        CurrentEnemy(latest) && ComparisonIndex < notebook.Entries.Count &&
        CurrentEnemy(notebook.Entries[ComparisonIndex]) &&
        (resultReferenceNumber > 0 || string.IsNullOrEmpty(notebook.Entries[ComparisonIndex].Batch));
    private int setting;
    private int enemy;
    private int arena;
    private int dressSlot;
    private int presetOffset;
    private int presetIndex = -1;
    private string presetName = "";
    private bool randomSeed;
    private bool finishing;
    private const float FinishDuration = 1.8f;
    private float finishStarted;
    private readonly bool[] batchEnemies = new bool[BattleSimulation.Enemies.Count];
    private readonly List<Record> batchRecords = new List<Record>();
    private List<Record> previousBatch;
    private bool comparableBatch;
    private int batchOffset;
    private int batchMetric;
    private int resultMetric = -1;
    private int historyMetric = 3;
    private int frameIndex;
    private int historyOffset;
    private int roomOffset;
    private int firstRecord;
    private int secondRecord = 1;
    private int speed = 1;
    private const float OpeningDuration = .90f;
    private float OpeningAge { get; set; } = OpeningDuration;
    private readonly BattlePlayback battlePlayback = new BattlePlayback();
    private bool openingPresented;
    private bool applicationPaused;
    private float entered;
    private float elapsed;
    private bool capture;
    private string roomName;
    private string playerName;
    private AudioSource meter;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        new GameObject("Paramon Game").AddComponent<ParamonGame>();
    }

    private void Awake()
    {
        useGUILayout = false;
        L.Initialize();
        RefreshLanguage();
        roomName = L.T("game.paramon_room");
        RubyText.Font = Resources.Load<Font>("ParamonJapanese");
        RubyText.Heavy = Resources.Load<Font>("ParamonHeavy");
        RubyText.Display = Resources.Load<Font>("DelaGothicOne");
        LoadArt();
        player = LoadPlayer();
        notebook = LoadNotebook();
        player.Generations ??= new List<Generation>();
        ResetDraft();
        if (player.Outfit == null || player.Outfit.Length != 6)
            player.Outfit = new int[6];
        player.Presets ??= new List<Preset>();
        player.Version = ProfileVersion;
        playerName = player.Name;
        meter = gameObject.AddComponent<AudioSource>();
        effectLevel = PlayerPrefs.GetInt("Paramon.Effects", 3);
        musicLevel = PlayerPrefs.GetInt("Paramon.Music", 3);
        meter.volume = Gains[effectLevel];
        meter.mute = PlayerPrefs.GetInt("Paramon.Muted", 0) != 0;
        LoadSounds();
        LoadGearSounds();
        Go(Page.Home);
        PrepareCapture();
    }

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void ParamonFirstFrame();

    private System.Collections.IEnumerator Start()
    {
        yield return new WaitForEndOfFrame();
        ParamonFirstFrame();
    }
#endif

    [Serializable]
    private sealed class MatchProfile
    {
        public int Version;
        public string Name;
        public BattleSettings Settings;
        public int[] Outfit;
    }

    private const int ProfileVersion = 2;
    private const int WireVersion = 3;

    private static Player LoadPlayer()
    {
        var profile = new Player();
        if (!PlayerPrefs.HasKey(PlayerKey))
            return profile;
        string json = PlayerPrefs.GetString(PlayerKey);
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "null")
            return profile;
        JsonUtility.FromJsonOverwrite(json, profile);
        if (profile.Version == ProfileVersion)
        {
            // 目盛りの間に残った値は、ホームと実演でも対戦時と同じ目盛りにそろえる。
            profile.Settings = profile.Settings.Normalized();
            return profile;
        }

        var previous = new LegacyProfile();
        JsonUtility.FromJsonOverwrite(json, previous);
        if (previous.Settings != null)
        {
            var old = previous.Settings;
            profile.Settings = BattleSettings.Default();
            profile.Settings.SetStep(1, Mathf.Clamp(Mathf.RoundToInt((old.ChargeTime - .3f) * 10), 0, 9));
            profile.Settings.SetStep(2, Mathf.Clamp(Mathf.RoundToInt(old.BurstShots) - 1, 0, 9));
            profile.Settings.SetStep(3, Mathf.RoundToInt(Mathf.Clamp01(old.InterruptThreshold) * 9));
            profile.Settings.SetStep(4, Mathf.RoundToInt(Mathf.Clamp01(old.GuardThreshold) * 9));
            profile.Settings.SetStep(6, Mathf.Clamp(Mathf.RoundToInt((old.GuardDuration - .2f) * 10), 0, 9));
            profile.Settings.SetStep(7, Mathf.Clamp(Mathf.RoundToInt((old.HealStart * 100 - 10) / 8), 0, 9));
        }
        profile.Outfit = new int[6];
        return profile;
    }

    private void PersistPlayer()
    {
        player.Name = RubyText.ExternalName(playerName);
        if (capture)
            return;
        PlayerPrefs.SetString(PlayerKey, JsonUtility.ToJson(player));
        PlayerPrefs.Save();
    }

    private void OnApplicationFocus(bool focused)
    {
        SetMusicSuspended(!focused || applicationPaused);
        if (!capture)
            battlePlayback.Suspend();
    }

    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        SetMusicSuspended(paused || !Application.isFocused);
        if (!capture)
            battlePlayback.Suspend();
        if (!paused)
            return;
        StopEnemyMoveSound();
        previewShotsPlayed = -1;
        if (dragSettings != null)
        {
            dragSettings = null;
            Stage.Preview(setting, player.Settings, true);
        }
        PersistPlayer();
    }

    private void OnDestroy()
    {
        DestroySounds();
        multiplayer?.Dispose();
    }

    private void Go(Page destination, Action restore = null)
    {
        if (destination == Page.Home)
            navigationHistory.Clear();
        else if (destination == Page.Multiplayer && page == Page.Result &&
                 navigationHistory.TryPeek(out var origin) && origin.Page == Page.Multiplayer)
        {
            Back();
            return;
        }
        else if (destination != page && page != Page.Battle &&
                 !(page == Page.Result && destination == Page.Battle))
        {
            RememberPage(restore);
        }

        if (destination == Page.Result)
            SaveResult();
        if (destination == Page.Learning && page == Page.BatchResult)
        {
            // 一括対戦の先頭の相手を、参加者が選んだ再戦相手とみなさない。
            referenceNumber = 0;
            resultMetric = -1;
            undoReference = null;
        }
        if (destination == Page.Learning && page == Page.Result && CurrentEnemy(latest))
        {
            referenceNumber = notebook.Entries.Count - notebook.Entries.IndexOf(latest);
            undoReference = null;
            viewedGeneration = null;
        }
        if (destination == Page.Home || destination == Page.Battle)
        {
            referenceNumber = 0;
            undoReference = null;
        }
        ShowPage(destination);
    }

    private void RememberPage(Action restore = null)
    {
        switch (page)
        {
        case Page.Learning:
            restore += CaptureLearningView();
            break;
        case Page.Result:
            restore += CaptureBattleState();
            break;
        case Page.BatchResult:
            var records = batchRecords.ToArray();
            var previous = previousBatch;
            var changes = batchChangedIndices.ToArray();
            var summary = (comparableBatch, batchChangedOnly, batchOffset, batchMetric);
            restore += () =>
            {
                batchRecords.Clear();
                batchRecords.AddRange(records);
                previousBatch = previous;
                batchChangedIndices.Clear();
                batchChangedIndices.AddRange(changes);
                (comparableBatch, batchChangedOnly, batchOffset, batchMetric) = summary;
            };
            break;
        case Page.History:
            int count = notebook.Entries.Count;
            int first = count - firstRecord;
            int second = count - secondRecord;
            var filters = (historyMetric, historyChangesOnly, largeSettings);
            int offset = count - historyOffset;
            restore += () =>
            {
                int currentCount = notebook.Entries.Count;
                firstRecord = count == 0 ? 0 : currentCount - first;
                secondRecord = count >= 2                             ? currentCount - second
                               : currentCount > 1 && firstRecord == 0 ? 1
                                                                      : 0;
                historyOffset = count == 0 ? 0 : (currentCount - offset) / 5 * 5;
                (historyMetric, historyChangesOnly, largeSettings) = filters;
            };
            break;
        case Page.Enemies:
        case Page.Showcase:
            var selection = (enemy, enemyRosterPage, arena);
            restore += () => (enemy, enemyRosterPage, arena) = selection;
            break;
        }
        navigationHistory.Push((page, restore));
    }

    private Action CaptureBattleState()
    {
        var battle = (result, latest, recordedPeerOutfit, networkBattle, localSecond, saved);
        var comparison = (resultReferenceNumber, resultMetric, enemy, arena);
        return () =>
        {
            (result, latest, recordedPeerOutfit, networkBattle, localSecond, saved) = battle;
            (resultReferenceNumber, resultMetric, enemy, arena) = comparison;
        };
    }

    private void Back()
    {
        if (page == Page.Multiplayer)
        {
            var session = multiplayer.State;
            bool joining = session is SessionState.Connecting or SessionState.Connected;
            if (joining || session is SessionState.Browsing or SessionState.Hosting)
            {
                bool returnToRooms = joining && !multiplayer.IsHost;
                DisconnectMultiplayer();
                ShowPage(Page.Multiplayer);
                if (returnToRooms)
                    BrowseLobby();
                return;
            }
        }
        if (navigationHistory.TryPop(out var previous))
            ShowPage(previous.Page, previous.Restore);
        else
            Go(Page.Home);
    }

    private void ShowPage(Page destination, Action restore = null)
    {
        if (page == Page.Learning)
        {
            trainer = null;
            trainingClip = null;
            editTrainingRoster = false;
            generationDetails = false;
            viewedGeneration = null;
        }
        bool staysInMatch = destination switch {
            Page.Multiplayer or Page.Result or Page.History or Page.Timeline or Page.Replay => true,
            Page.Battle => networkBattle,
            _ => false
        };
        if (!staysInMatch)
            DisconnectMultiplayer();
        StopMovePreview();
        StopEnemyMoveSound();
        inRoom = false;
        visiblePeer = null;
        previousPreview = null;
        dragSettings = null;
        previewShotsPlayed = -1;
        restore?.Invoke();
        if (destination == Page.Presets)
            pendingPresetAction = PresetAction.None;
        ignitionPending = destination == Page.Home;
        page = destination;
        entered = Time.unscaledTime;
        if (destination == Page.Multiplayer && multiplayer?.State == SessionState.Connected)
            multiplayer.SendAction("ready");
        switch (page)
        {
        case Page.Home:
            homeGenerationIndex = ActiveGenerationIndex;
            goto case Page.Dress;
        case Page.Dress:
            Stage.Show(0, -1, player.Outfit, dress: page == Page.Dress, home: page == Page.Home);
            if (page == Page.Dress)
                Stage.FaceOutfit(dressSlot);
            break;
        case Page.Settings:
            Stage.Show(0, ActorModel.TrainingTarget, player.Outfit, arena: arena);
            Stage.Preview(setting, player.Settings);
            break;
        case Page.Multiplayer when multiplayer?.State == SessionState.Connected:
            UpdateRoomModels(multiplayer.State);
            break;
        case Page.Showcase:
            Stage.Show(enemy + 1, -1, null, arena: arena, showcase: true);
            break;
        case Page.Enemies:
            ShowEnemy();
            break;
        case Page.Result:
            Stage.Celebrate(player.Outfit, latest.Outcome, latest.Arena, ShowResultComparison);
            break;
        case Page.Replay:
            BeginReplay();
            break;
        case Page.Battle:
            Stage.Show(0, MirrorFight ? 0 : latest.Enemy + 1, player.Outfit, recordedPeerOutfit,
                       latest.Arena);
            Stage.Display(result.Frames, 0, localSecond, 0, true);
            break;
        default:
            Stage.Hide();
            break;
        }
    }

    private void ShowEnemy()
    {
        StopMovePreview();
        Stage.Show(0, enemy + 1, player.Outfit, arena: arena, selection: true);
    }

    private void Update()
    {
        if (page == Page.Learning && trainer != null)
        {
            if (capture && Capture.MotionTime >= 0)
                DisplayTrainingClip(motionStart + Capture.MotionTime * 2);
            else if (!capture && !applicationPaused && Application.isFocused)
                UpdateTraining();
        }
        UpdateMovePreview();
        UpdateEnemyMoveSound();
        if (!capture && multiplayer != null)
        {
            multiplayer.Poll();
            var state = multiplayer.State;
            if (state == SessionState.Connected && previousSessionState != SessionState.Connected)
                multiplayer.SendAction(MatchProfileJson());
            if (state == SessionState.Idle || state == SessionState.Hosting ||
                state == SessionState.Browsing || state == SessionState.Failed ||
                state == SessionState.Disconnected)
            {
                peer = null;
                peerReady = false;
            }
            previousSessionState = state;
            if (page == Page.Multiplayer)
                UpdateRoomModels(state);
        }

        MixMusic();
        if (ignitionPending && (!capture || Capture.MotionTime >= 0))
        {
            ignitionPending = false;
            if (!meter.mute)
                meter.PlayOneShot(ignition, .64f);
        }
        if (capture && page == Page.Home && Capture.MotionTime >= 0)
        {
            int tick = Mathf.RoundToInt(Capture.MotionTime * 60);
            if ((tick == 57 || tick == 199) && Stage.React())
                PlayGear(visorReply);
        }
        if (capture && Capture.MotionTime == 0 && page == Page.Dress)
        {
            Stage.React(dressSlot);
            PlayGear(latch);
        }

        if (page == Page.Replay && capture && Capture.MotionTime >= 0)
        {
            float motionTime = Capture.MotionTime;
            replayPlaying = true;
            int previousReplayIndex = replayIndex;
            AdvanceReplay(motionStart + motionTime * .5f);
            if (motionTime > 0)
                PlayBattleSounds(previousReplayIndex, replayIndex, motionTime, .5f);
        }
        else if (page == Page.Replay && replayPlaying)
        {
            int previousReplayIndex = replayIndex;
            AdvanceReplay(replayTime + Time.unscaledDeltaTime * .5f);
            PlayBattleSounds(previousReplayIndex, replayIndex, Time.unscaledTime, .5f);
        }
        if (page != Page.Battle)
            return;
        if (!capture || Capture.MotionTime >= 0)
            PlayLandings();
        if (capture)
        {
            if (Capture.MotionTime >= 0)
            {
                float motionTime = Capture.MotionTime;
                float clock = motionStart + motionTime;
                if (finishing)
                {
                    if (clock >= result.Duration + FinishDuration)
                        Go(Page.Result);
                    return;
                }
                if (motionStart < 0)
                {
                    if (motionTime == 0)
                        PlayOpening();
                    OpeningAge = Mathf.Min(motionTime, OpeningDuration);
                    Stage.LineUp(OpeningAge / OpeningDuration);
                }
                elapsed = Mathf.Clamp(clock, 0, result.Duration);
                if (motionTime == 0)
                    frameIndex = 0;
                int previousCaptureIndex = frameIndex;
                while (frameIndex + 1 < result.Frames.Count && result.Frames[frameIndex + 1].Time <= elapsed)
                    frameIndex++;
                Stage.Display(result.Frames, frameIndex, localSecond, elapsed, motionTime == 0);
                // 最初のコマは撮影位置まで進め、そこまでの行動音は鳴らさない。
                if (motionTime > 0)
                    PlayBattleSounds(previousCaptureIndex, frameIndex, motionTime, 1f);
                if (elapsed >= result.Duration)
                    FinishBattle();
            }
            return;
        }

        float now = Time.unscaledTime;
        if (finishing)
        {
            if (Time.time - finishStarted >= FinishDuration)
                Go(Page.Result);
            return;
        }

        if (applicationPaused || !Application.isFocused)
        {
            battlePlayback.Suspend();
            return;
        }
        // Unityの描画に対応したゲーム時間で再生する。復帰時の壁時計の飛びは加えない。
        float displayDelta = battlePlayback.FrameDelta(Time.deltaTime);
        if (OpeningAge < OpeningDuration)
        {
            if (!openingPresented)
            {
                openingPresented = true;
                PlayOpening();
            }
            OpeningAge = Mathf.Min(OpeningAge + displayDelta, OpeningDuration);
            Stage.LineUp(OpeningAge / OpeningDuration);
            return;
        }

        elapsed = BattlePlayback.Advance(elapsed, result.Duration, displayDelta, speed);
        int previousFrameIndex = frameIndex;
        while (frameIndex + 1 < result.Frames.Count && result.Frames[frameIndex + 1].Time <= elapsed)
            frameIndex++;
        Stage.Display(result.Frames, frameIndex, localSecond, elapsed, false);
        PlayBattleSounds(previousFrameIndex, frameIndex, now, speed);
        if (elapsed >= result.Duration)
            FinishBattle();
    }

    private void FinishBattle()
    {
        if (finishing)
            return;
        battlePlayback.CancelSkip();
        OpeningAge = OpeningDuration;
        elapsed = result.Duration;
        frameIndex = result.Frames.Count - 1;
        Stage.Display(result.Frames, frameIndex, localSecond, elapsed, false);
        Stage.Finish(latest.Outcome == 0 ? -1 : latest.Outcome == 1 ? 0 : 1);
        PlayOutcomeSound(latest.Outcome);
        finishing = true;
        finishStarted = Time.time;
    }

    private static int FixedSeed(int opponent) => 23087 + opponent;

    private int SoloSeed(int opponent) => capture && randomSeed ? UnityEngine.Random.Range(1, 999999999)
                                                                : FixedSeed(opponent);

    private void StartSolo(int seed)
    {
        PersistPlayer();
        networkBattle = false;
        localSecond = false;
        StartBattle(BattleSimulation.Run(player.Settings, enemy, seed), GameCopy.EnemyName(enemy), seed);
    }

    private bool MirrorFight => latest.Multiplayer || latest.HasOpponentSettings;

    private void StartBattle(BattleResult battle, string opponent, int seed,
                             BattleSettings leftSettings = null, BattleSettings opponentSettings = null)
    {
        result = battle;
        recordedPeerOutfit = networkBattle ? peer.Outfit : opponentSettings != null ? player.Outfit : null;
        latest = MakeRecord(battle, opponent, enemy, seed);
        if (leftSettings != null)
            latest.Settings = leftSettings.Clone();
        latest.OpponentSettings = opponentSettings?.Clone();
        latest.HasOpponentSettings = opponentSettings != null;
        resultReferenceNumber = MirrorFight ? 0 : referenceNumber;
        saved = false;
        Record source = ReferenceRecord;
        if (MirrorFight || !CurrentEnemy(source) || source.Enemy != enemy || source.Seed != seed)
            resultMetric = -1;
        finishing = false;
        frameIndex = 0;
        elapsed = 0;
        speed = 1;
        OpeningAge = capture ? OpeningDuration : 0;
        openingPresented = false;
        battlePlayback.Reset();
        raisedFeet = 0;
        lastLanding = float.NegativeInfinity;
        Go(Page.Battle);
        if (!capture)
            Stage.LineUp(0);
    }

    private Record MakeRecord(BattleResult battle, string opponent, int opponentIndex, int seed)
    {
        bool won = localSecond ? !battle.Won && !battle.Draw : battle.Won;
        float hp = localSecond ? battle.EnemyHp : battle.PlayerHp;
        var stats = localSecond ? battle.EnemyStats : battle.PlayerStats;
        return new Record { Version = ProfileVersion,
                            Rules = BattleSimulation.RulesVersion,
                            Date = DateTime.Now.ToString("MM/dd HH:mm"),
                            Opponent = opponent,
                            Multiplayer = networkBattle,
                            Enemy = opponentIndex,
                            Seed = seed,
                            Outcome = battle.Draw ? 0
                                      : won       ? 1
                                                  : -1,
                            Time = battle.Duration,
                            PlayerHp = hp,
                            OpponentHp = localSecond ? battle.PlayerHp : battle.EnemyHp,
                            Settings = player.Settings.Clone(),
                            Arena = networkBattle ? 0 : arena,
                            NoIncomingAttacks = stats.IncomingAttacks == 0,
                            Metrics =
                                new[] { won ? 1f : 0f, hp, battle.Duration, stats.Attacks, stats.HitRate,
                                        stats.DodgeRate, stats.Healing, stats.EnergyDepletions } };
    }

    private void SaveResult()
    {
        if (saved)
            return;
        notebook.Entries.Insert(0, latest);
        firstRecord = 0;
        secondRecord = 1;
        historyOffset = 0;
        PersistHistory();
        saved = true;
    }

    private void PersistHistory()
    {
        if (capture)
            return;
        PlayerPrefs.SetString(HistoryKey, JsonUtility.ToJson(notebook));
        PlayerPrefs.Save();
    }

    private string MatchProfileJson()
    {
        return JsonUtility.ToJson(new MatchProfile { Version = WireVersion, Name = player.Name,
                                                     Settings = player.Settings, Outfit = player.Outfit });
    }

    private void OpenMultiplayer()
    {
        if (multiplayer == null)
        {
            multiplayer = new LocalMultiplayer();
            multiplayer.ActionReceived += json =>
            {
                if (json == "ready")
                {
                    peerReady = peer != null;
                    return;
                }
                peer = ReadPeer(json);
                peerReady = peer != null;
            };
            multiplayer.MatchStarted += match =>
            {
                MatchProfile host = ReadPeer(match.SettingsJson);
                if (page is not(Page.Multiplayer or Page.Battle) || host == null ||
                    multiplayer.IsHost && peer == null)
                    return;
                if (page == Page.Battle)
                    SaveResult();
                peerReady = false;
                networkBattle = true;
                localSecond = !multiplayer.IsHost;
                if (localSecond)
                    peer = host;
                BattleSettings guest = localSecond ? player.Settings : peer.Settings;
                var battle = BattleSimulation.Run(host.Settings, guest, match.Seed);
                StartBattle(battle, RubyText.ExternalName(multiplayer.PeerName), match.Seed);
            };
        }
        Go(Page.Multiplayer);
    }

    private static MatchProfile ReadPeer(string json)
    {
        MatchProfile profile;
        try
        {
            profile = JsonUtility.FromJson<MatchProfile>(json);
        }
        catch (ArgumentException)
        {
            return null;
        }
        if (profile?.Settings == null || !profile.Settings.ValidPolicy() || profile.Version != WireVersion ||
            profile.Outfit?.Length != 6)
            return null;
        foreach (int piece in profile.Outfit)
        {
            if (piece < 0 || piece > 2)
                return null;
        }
        var allowed = BattleSettings.Default();
        for (int index = 0; index < BattleSettings.ParameterCount; index++)
        {
            float value = profile.Settings.GetValue(index);
            if (float.IsNaN(value) || float.IsInfinity(value))
                return null;
            allowed.SetStep(index, profile.Settings.GetStep(index));
            if (!Mathf.Approximately(value, allowed.GetValue(index)))
                return null;
        }
        profile.Name = RubyText.ExternalName(profile.Name);
        return profile;
    }

    private void DisconnectMultiplayer()
    {
        if (multiplayer == null || multiplayer.State == SessionState.Idle)
            return;
        multiplayer.Stop();
        previousSessionState = SessionState.Idle;
        peer = null;
        peerReady = false;
    }

    private static string Outcome(int outcome) => outcome == 1   ? L.T("game.victory")
                                                  : outcome == 0 ? L.T("game.draw")
                                                                 : L.T("game.defeat");

    private readonly Color steelTint = new Color32(151, 191, 238, 255);
    private Color OutcomeColor(int outcome) => outcome == 1 ? orange : outcome == 0 ? gold : coral;
}
}
