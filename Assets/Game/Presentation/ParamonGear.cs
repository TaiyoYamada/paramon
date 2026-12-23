using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const float MusicDuckGain = .75f;
    private static readonly float[] Gains = { 0, .25f, .5f, 1 };
    private int effectLevel, musicLevel;
    private const float LandingDuckGain = .35f;
    private const float MusicDuckHold = .14f;
    private const float MusicDuckRelease = .24f;
    private static readonly string[] MusicTracks = { "BayTheme", "MatchTheme", "OrbitTheme", "FallsTheme" };
    private readonly AudioSource[] musicSources = new AudioSource[MusicTracks.Length];
    private readonly float[] musicGains = new float[MusicTracks.Length];
    private readonly bool[] musicStarted = new bool[MusicTracks.Length];
    private bool musicSuspended;
    private AudioSource landingSource;
    private float lastPrioritySoundAt = float.NegativeInfinity;
    private AudioClip ignition, visorReply, latch, release;
    private readonly AudioClip[] sole = new AudioClip[2];
    private bool ignitionPending;
    private int raisedFeet;
    private float lastLanding;
    private float lastGear = float.NegativeInfinity;

    private void LoadGearSounds()
    {
        for (int i = 0; i < MusicTracks.Length; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0;
            source.clip = Resources.Load<AudioClip>(MusicTracks[i]);
            musicSources[i] = source;
        }
        landingSource = gameObject.AddComponent<AudioSource>();
        landingSource.playOnAwake = false;
        var startup = SoundBuffer(.92f);
        AddNoise(startup, 0, .30f, .21f, .094f, .015f);
        AddVoice(startup, .012f, .43f, 68, 142, .15f, .21f, .57f);
        AddVoice(startup, .088f, .44f, 169, 293.66f, .081f, .38f, .66f);
        AddVoice(startup, .21f, .36f, 312, 440, .064f, .14f, .77f);
        AddNoise(startup, .34f, .063f, .23f, .70f, .17f);
        AddVoice(startup, .35f, .46f, 589, 587.33f, .125f, .25f, .32f);
        AddVoice(startup, .412f, .49f, 879, 880, .072f, .12f, .29f);
        AddVoice(startup, .426f, .35f, 148, 146.83f, .083f, .16f, .49f);
        ignition = CreateSpatialSound("Visor ready", startup, 0, .42f);

        var answer = SoundBuffer(.31f);
        AddVoice(answer, 0, .095f, 371, 440, .14f, .27f, .48f);
        AddVoice(answer, .078f, .22f, 590, 587, .14f, .22f, .39f);
        AddVoice(answer, .086f, .14f, 221, 220, .082f, .18f, .43f);
        visorReply = CreateSpatialSound("Pilot reply", answer, 0, .29f);

        var lockIn = SoundBuffer(.29f);
        AddNoise(lockIn, 0, .12f, .29f, .41f, .062f);
        AddVoice(lockIn, .016f, .116f, 365, 179, .17f, .94f, .44f);
        AddNoise(lockIn, .079f, .049f, .39f, .91f, .21f);
        AddVoice(lockIn, .081f, .19f, 168, 105, .36f, .33f, .29f);
        AddVoice(lockIn, .09f, .16f, 1051, 1027, .091f, .58f, .16f);
        latch = CreateSound("Armor lock", lockIn);
        var unlock = SoundBuffer(.245f);
        AddVoice(unlock, 0, .104f, 240, 384, .21f, .6f, .4f);
        AddNoise(unlock, .046f, .194f, .30f, .49f, .05f);
        AddVoice(unlock, .056f, .156f, 637, 681, .096f, .17f, .28f);
        release = CreateSound("Pressure release", unlock);

        for (int i = 0; i < sole.Length; i++)
        {
            var step = SoundBuffer(.235f);
            AddVoice(step, 0, .196f, 145 + i * 22, 74 + i * 7, .35f, .38f, .29f);
            AddNoise(step, .004f, .112f, .23f, .28f, .035f);
            AddNoise(step, .032f + i * .007f, .054f, .18f, .79f, .42f);
            AddVoice(step, .034f, .193f, 467 + i * 48, 384 + i * 36, .086f, .57f, .22f);
            sole[i] = CreateSpatialSound("Deck step " + i, step, 0, .28f);
        }
    }

    private void SetMusicSuspended(bool suspended)
    {
        if (capture || musicSuspended == suspended)
            return;
        musicSuspended = suspended;
        for (int i = 0; i < musicSources.Length; i++)
        {
            if (musicGains[i] == 0)
                continue;
            if (suspended)
                musicSources[i].Pause();
            else
                musicSources[i].UnPause();
        }
    }

    private float MixClock => capture ? Capture.MotionTime : Time.unscaledTime;

    private void MixMusic()
    {
        float now = MixClock;
        if (capture && now < 0)
            return;
        if (meter.mute || lastSoundResult != result || now < lastPrioritySoundAt)
            lastPrioritySoundAt = float.NegativeInfinity;

        bool battleMusic = page is Page.Battle or Page.Replay;
        int currentTrack = battleMusic ? latest.Arena + 1 : 0;
        float bayTarget = PlayingMovePreview && effectLevel > 0 ? .21f * MusicDuckGain : .21f;
        float duckAge = now - lastPrioritySoundAt;
        float recovery = Mathf.SmoothStep(0, 1, (duckAge - MusicDuckHold) / MusicDuckRelease);

        if (!musicSuspended)
        {
            float delta = capture ? 1f / 60 : Time.unscaledDeltaTime;
            for (int i = 0; i < musicSources.Length; i++)
            {
                var source = musicSources[i];
                float target = i == currentTrack ? (i == 0 ? bayTarget : .235f) : 0;
                float duck = i == 0 ? 1 : Mathf.Lerp(MusicDuckGain, 1, recovery);
                float previousGain = musicGains[i];
                musicGains[i] = Mathf.MoveTowards(previousGain, target, delta * (target > 0 ? .32f : .68f));
                source.volume = musicGains[i] * duck * Gains[musicLevel];
                source.mute = meter.mute;
                // 画面を切り替えても曲の途中から続けられるよう、フェード後に一時停止する。
                if (previousGain > 0 && musicGains[i] == 0)
                    source.Pause();
                else if (previousGain == 0 && musicGains[i] > 0)
                {
                    if (musicStarted[i])
                        source.UnPause();
                    else
                    {
                        source.Play();
                        musicStarted[i] = true;
                    }
                }
            }
        }

        landingSource.mute = meter.mute;
        landingSource.volume = Gains[effectLevel] * Mathf.Lerp(LandingDuckGain, 1, recovery);
        if (meter.mute && movePreviewAudio && movePreviewAudio.isPlaying)
            movePreviewAudio.Stop();
    }

    private void DuckForBattleSound(float now)
    {
        if (page != Page.Battle || effectLevel == 0 || now == lastPrioritySoundAt)
            return;

        // ミックスの更新と接地音の後に鳴るので、このコマから音量を下げる。
        lastPrioritySoundAt = now;
        int track = latest.Arena + 1;
        musicSources[track].volume = musicGains[track] * MusicDuckGain * Gains[musicLevel];
        landingSource.volume = LandingDuckGain * Gains[effectLevel];
    }

    private void PlayGear(AudioClip sound)
    {
        if (meter.mute || Time.unscaledTime - lastGear < .095f)
            return;
        lastGear = Time.unscaledTime;
        meter.PlayOneShot(sound, .60f);
    }

    private void PlayLandings()
    {
        // 姿勢確定後の足の高さから接地だけを拾う。再生位置を飛ばすリプレイには使わない。
        int raised = Stage.RaisedFeet;
        int landed = raisedFeet & ~raised;
        raisedFeet = raised;
        if (landed == 0 || meter.mute || finishing)
            return;
        float now = MixClock;
        if (now - lastLanding < .126f || now - lastBattleSoundAt < .055f)
            return;
        lastLanding = now;
        landingSource.PlayOneShot(sole[(landed & 0x55) == 0 ? 1 : 0], (landed & 15) == 0 ? .24f : .32f);
    }
}
}
