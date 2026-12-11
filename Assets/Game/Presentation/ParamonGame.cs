using System;
using System.Collections.Generic;
using Paramon.Battle;
using Paramon.Multiplayer;
using UnityEngine;

namespace Paramon.Presentation
{
    public sealed partial class ParamonGame : MonoBehaviour
    {
        private enum Page { Home, Dress, Settings, Enemies, Battle, Result, History, Multiplayer }

        [Serializable]
        private sealed class Player
        {
            public string Name = "プレイヤー";
            public BattleSettings Settings = BattleSettings.Default();
            public int Color;
            public int Accessory;
        }

        [Serializable]
        private sealed class Record
        {
            public string Date;
            public string Opponent;
            public bool Multiplayer;
            public int Enemy;
            public int Seed;
            public int Outcome;
            public float Time;
            public float PlayerHp;
            public float OpponentHp;
            public BattleSettings Settings;
        }

        [Serializable]
        private sealed class Notebook
        {
            public List<Record> Entries = new List<Record>();
        }

        private const string PlayerKey = "Paramon.Player.v1";
        private const string HistoryKey = "Paramon.Notebook.v1";
        private readonly Color ink = new Color32(12, 18, 48, 255);
        private readonly Color white = new Color32(255, 249, 239, 255);
        private readonly Color muted = new Color32(182, 196, 235, 255);
        private readonly Color blue = new Color32(79, 110, 249, 255);
        private readonly Color mint = new Color32(98, 245, 216, 255);
        private readonly Color gold = new Color32(255, 213, 89, 255);
        private readonly Color pink = new Color32(255, 129, 167, 255);
        private readonly Color[] palette =
        {
            new Color32(81, 175, 255, 255), new Color32(255, 219, 81, 255),
            new Color32(198, 118, 255, 255), new Color32(100, 224, 140, 255),
            new Color32(255, 144, 151, 255)
        };

        private Page page;
        private Page returnFromHistory;
        private Player player;
        private Player peer;
        private Notebook notebook;
        private BattleResult result;
        private Record latest;
        private LocalMultiplayer multiplayer;
        private SessionState previousSessionState;
        private bool networkBattle;
        private bool localSecond;
        private bool peerReady;
        private bool saved;
        private bool expanded;
        private int setting;
        private int enemy;
        private int enemyVariant;
        private int frameIndex;
        private int historyOffset;
        private int roomOffset;
        private int firstRecord;
        private int secondRecord = 1;
        private int speed = 1;
        private float battleStart;
        private float entered;
        private float elapsed;
        private bool capture;
        private string roomName = "パラモンルーム";
        private string playerName;
        private AudioSource meter;
        private AudioClip click;
        private AudioClip attack;
        private AudioClip finish;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            new GameObject("Paramon Game").AddComponent<ParamonGame>();
        }

        private void Awake()
        {
            RubyText.Font = Resources.Load<Font>("ParamonJapanese");
            player = Load(PlayerKey, new Player());
            notebook = Load(HistoryKey, new Notebook());
            playerName = player.Name;
            meter = gameObject.AddComponent<AudioSource>();
            click = Tone("tap", .10f, 420, 770);
            attack = Tone("impact", .17f, 270, 75);
            finish = Tone("result", .47f, 450, 900);
            Go(Page.Home);
            PrepareCapture();
        }

        private static T Load<T>(string key, T fallback) where T : class
        {
            return PlayerPrefs.HasKey(key) ? JsonUtility.FromJson<T>(PlayerPrefs.GetString(key)) ?? fallback : fallback;
        }

        private void PersistPlayer()
        {
            player.Name = RubyText.ExternalName(playerName);
            if (capture)
                return;
            PlayerPrefs.SetString(PlayerKey, JsonUtility.ToJson(player));
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                PersistPlayer();
        }

        private void OnDestroy() => multiplayer?.Dispose();

        private static AudioClip Tone(string name, float seconds, float from, float to)
        {
            const int rate = 24000;
            var samples = new float[Mathf.RoundToInt(rate * seconds)];
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                phase += Mathf.Lerp(from, to, t) / rate;
                float envelope = Mathf.Min(1, t * 30) * Mathf.Pow(1 - t, 2);
                samples[i] = (Mathf.Sin(phase * Mathf.PI * 2) + .2f * Mathf.Sin(phase * Mathf.PI * 4)) * envelope * .25f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Go(Page destination)
        {
            if (destination == Page.History)
                returnFromHistory = page;
            if (destination == Page.Result)
                SaveResult();
            page = destination;
            entered = Time.unscaledTime;
            if (destination == Page.Multiplayer && multiplayer?.State == SessionState.Connected)
                multiplayer.SendAction("ready");
            switch (page)
            {
                case Page.Home:
                case Page.Dress:
                    Stage.Show(0, -1, player.Color, 0, player.Accessory);
                    break;
                case Page.Enemies:
                    ShowEnemy();
                    break;
                case Page.Battle:
                    Stage.Show(0, networkBattle ? 0 : enemy + 1, player.Color,
                        networkBattle ? peer.Color : EnemyColor, player.Accessory,
                        networkBattle ? peer.Accessory : 0);
                    break;
                default:
                    Stage.Hide();
                    break;
            }
        }

        private int EnemyColor => (enemy + enemyVariant) % GameCopy.Colors.Length;

        private void ShowEnemy() => Stage.Show(0, enemy + 1, player.Color, EnemyColor, player.Accessory);

        private void Update()
        {
            if (multiplayer != null)
            {
                multiplayer.Poll();
                var state = multiplayer.State;
                if (state == SessionState.Connected && previousSessionState != SessionState.Connected)
                    multiplayer.SendAction(JsonUtility.ToJson(player));
                if (state == SessionState.Idle || state == SessionState.Hosting || state == SessionState.Browsing ||
                    state == SessionState.Failed || state == SessionState.Disconnected)
                {
                    peer = null;
                    peerReady = false;
                }
                previousSessionState = state;
            }

            if (page != Page.Battle)
                return;
            if (capture)
                return;

            float now = Time.unscaledTime;
            elapsed = Mathf.Min(elapsed + (now - battleStart) * speed, result.Duration);
            battleStart = now;
            int previous = frameIndex;
            while (frameIndex + 1 < result.Frames.Count && result.Frames[frameIndex + 1].Time <= elapsed)
                frameIndex++;
            if (frameIndex != previous)
            {
                var oldFrame = result.Frames[previous];
                var frame = result.Frames[frameIndex];
                AnimateSide(0, localSecond ? oldFrame.EnemyAction : oldFrame.PlayerAction,
                    localSecond ? frame.EnemyAction : frame.PlayerAction,
                    localSecond ? frame.EnemyHit : frame.PlayerHit);
                AnimateSide(1, localSecond ? oldFrame.PlayerAction : oldFrame.EnemyAction,
                    localSecond ? frame.PlayerAction : frame.EnemyAction,
                    localSecond ? frame.PlayerHit : frame.EnemyHit);
                if (frame.PlayerHit || frame.EnemyHit)
                    meter.PlayOneShot(attack);
            }
            if (elapsed >= result.Duration)
            {
                meter.PlayOneShot(finish);
                Go(Page.Result);
            }
        }

        private static void AnimateSide(int side, BattleAction before, BattleAction after, bool hit)
        {
            if (hit)
                Stage.Act(side, "hit");
            else if (before != after)
                Stage.Act(side, after.ToString().ToLowerInvariant());
        }

        private void StartSolo(int seed)
        {
            PersistPlayer();
            networkBattle = false;
            localSecond = false;
            StartBattle(BattleSimulation.Run(player.Settings, enemy, seed), GameCopy.Enemies[enemy], seed);
        }

        private void StartBattle(BattleResult battle, string opponent, int seed)
        {
            result = battle;
            bool won = localSecond ? !battle.Won && !battle.Draw : battle.Won;
            latest = new Record
            {
                Date = DateTime.Now.ToString("MM/dd HH:mm"),
                Opponent = opponent,
                Multiplayer = networkBattle,
                Enemy = enemy,
                Seed = seed,
                Outcome = battle.Draw ? 0 : won ? 1 : -1,
                Time = battle.Duration,
                PlayerHp = localSecond ? battle.EnemyHp : battle.PlayerHp,
                OpponentHp = localSecond ? battle.PlayerHp : battle.EnemyHp,
                Settings = player.Settings.Clone()
            };
            saved = false;
            frameIndex = 0;
            elapsed = 0;
            speed = 1;
            battleStart = Time.unscaledTime;
            Go(Page.Battle);
        }

        private void SaveResult()
        {
            if (saved)
                return;
            notebook.Entries.Insert(0, latest);
            firstRecord = 0;
            secondRecord = 1;
            historyOffset = 0;
            if (!capture)
            {
                PlayerPrefs.SetString(HistoryKey, JsonUtility.ToJson(notebook));
                PlayerPrefs.Save();
            }
            saved = true;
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
                    Player host = ReadPeer(match.SettingsJson);
                    if (host == null || multiplayer.IsHost && peer == null)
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

        private static Player ReadPeer(string json)
        {
            Player profile;
            try
            {
                profile = JsonUtility.FromJson<Player>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
            if (profile?.Settings == null || profile.Color < 0 || profile.Color >= GameCopy.Colors.Length ||
                profile.Accessory < 0 || profile.Accessory >= GameCopy.Accessories.Length)
                return null;
            foreach (var setting in GameCopy.Settings)
            {
                float value = setting.Get(profile.Settings);
                if (float.IsNaN(value) || value < setting.Min - .0001f || value > setting.Max + .0001f)
                    return null;
            }
            if (profile.Settings.HealStart > profile.Settings.HealEnd ||
                profile.Settings.RefillStart > profile.Settings.RefillEnd)
                return null;
            profile.Name = RubyText.ExternalName(profile.Name);
            return profile;
        }

        private void LeaveMultiplayer()
        {
            multiplayer.Stop();
            previousSessionState = SessionState.Idle;
            peer = null;
            peerReady = false;
            Go(Page.Home);
        }

        private static string Outcome(int outcome) =>
            outcome == 1 ? "［勝利{しょうり}］" : outcome == 0 ? "［引{ひ}］き［分{わ}］け" : "［敗北{はいぼく}］";

        private Color OutcomeColor(int outcome) => outcome == 1 ? mint : outcome == 0 ? gold : pink;
    }
}
