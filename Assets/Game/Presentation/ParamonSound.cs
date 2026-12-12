using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const int SoundRate = 44100;
    private readonly List<AudioClip> generatedSounds = new();
    private AudioClip tap;
    private AudioClip confirm;
    private AudioClip[] stepTaps;
    private AudioClip opening;
    private AudioClip victory;
    private AudioClip defeat;
    private AudioClip draw;
    private AudioClip[] launches;
    private AudioClip[] battleSounds;
    private BattleCue lastBattleCue;
    private float lastBattleSoundAt = float.NegativeInfinity;
    private float lastUiSoundAt = float.NegativeInfinity;
    private float lastConfirmSoundAt = float.NegativeInfinity;

    // 同時に起きたときは、発射よりも命中や防御の手応えを優先する。
    private enum BattleCue
    {
        None,
        Launch,
        Refill,
        Heal,
        Dodge,
        Guard,
        Impact,
        Block
    }

    private void LoadSounds()
    {
        var pressed = SoundBuffer(.084f);
        AddVoice(pressed, 0, .066f, 296, 212, .24f, .31f, .26f);
        AddVoice(pressed, 0, .031f, 487, 355, .075f, .22f, .24f);
        AddVoice(pressed, .026f, .053f, 430, 380, .075f, .11f, .27f);
        AddNoise(pressed, 0, .022f, .075f, .19f, .06f);
        tap = CreateSound("Tap", pressed);

        var accepted = SoundBuffer(.174f);
        AddVoice(accepted, 0, .066f, 330, 258, .18f, .24f, .23f);
        AddVoice(accepted, .013f, .141f, 523, 523, .22f, .10f, .32f);
        AddVoice(accepted, .028f, .141f, 659, 659, .13f, .08f, .31f);
        AddVoice(accepted, .028f, .071f, 1047, 1047, .037f, .07f, .22f);
        AddNoise(accepted, 0, .024f, .065f, .19f, .06f);
        confirm = CreateSound("Confirm", accepted);

        stepTaps = new AudioClip[BattleSettings.StepCount];
        for (int step = 0; step < stepTaps.Length; step++)
        {
            float frequency = 392 * Mathf.Pow(1.1f, step);
            var notch = SoundBuffer(.068f);
            AddVoice(notch, 0, .066f, frequency, frequency, .21f, .14f, .36f);
            AddVoice(notch, 0, .034f, frequency * 4, frequency * 4, .028f, .06f, .27f);
            AddVoice(notch, 0, .022f, 240, 175, .05f, .20f, .22f);
            AddNoise(notch, 0, .019f, .085f, .24f, .05f);
            stepTaps[step] = CreateSound($"Notch {step + 1}", notch);
        }

        // 0.18秒のバッジ着地に合わせ、初手の前に余韻を収める。
        var faceoff = SoundBuffer(.74f);
        AddNoise(faceoff, .02f, .20f, .31f, .42f, .036f);
        AddVoice(faceoff, .044f, .136f, 150, 297, .11f, .54f, .72f);
        AddNoise(faceoff, .18f, .044f, .25f, .36f, .068f);
        AddVoice(faceoff, .18f, .116f, 238, 149, .19f, .38f, .26f);
        AddVoice(faceoff, .18f, .17f, 676, 668, .18f, .42f, .35f);
        AddVoice(faceoff, .183f, .14f, 1049, 1037, .072f, .24f, .27f);
        AddVoice(faceoff, .29f, .09f, 865, 822, .066f, .27f, .30f);
        AddNoise(faceoff, .52f, .18f, .16f, .29f, .047f);
        AddVoice(faceoff, .53f, .21f, 397, 645, .078f, .17f, .48f);
        opening = CreateSound("Opening", faceoff);

        battleSounds = new AudioClip[(int)BattleCue.Block + 1];

        launches = new AudioClip[(int)BattleElement.Lightning + 1];

        var fire = SoundBuffer(.27f);
        AddVoice(fire, 0, .17f, 204, 88, .28f, .53f, .39f);
        AddVoice(fire, .014f, .20f, 498, 236, .10f, .58f, .44f);
        AddNoise(fire, .012f, .25f, .52f, .24f, .032f);
        launches[(int)BattleElement.Fire] = CreateSound("Fire Launch", fire);

        var ice = SoundBuffer(.31f);
        AddVoice(ice, 0, .13f, 216, 105, .23f, .40f, .34f);
        AddVoice(ice, .013f, .27f, 784, 784, .15f, .08f, .47f);
        AddVoice(ice, .019f, .28f, 1568, 1568, .062f, .06f, .39f);
        AddVoice(ice, .03f, .23f, 2146, 2136, .032f, .05f, .29f);
        launches[(int)BattleElement.Ice] = CreateSound("Ice Launch", ice);

        var lightning = SoundBuffer(.24f);
        AddVoice(lightning, 0, .062f, 232, 125, .27f, .73f, .38f);
        AddNoise(lightning, 0, .046f, .28f, .48f, .07f);
        AddVoice(lightning, .052f, .072f, 278, 139, .23f, .83f, .39f);
        AddNoise(lightning, .052f, .049f, .22f, .48f, .07f);
        AddVoice(lightning, .06f, .17f, 685, 302, .105f, 1.41f, .42f);
        launches[(int)BattleElement.Lightning] = CreateSound("Lightning Launch", lightning);

        var refill = SoundBuffer(.213f);
        AddVoice(refill, 0, .093f, 228, 362, .24f, .42f, .33f);
        AddVoice(refill, .068f, .131f, 427, 570, .18f, .21f, .30f);
        AddNoise(refill, 0, .081f, .14f, .29f, .065f);
        battleSounds[(int)BattleCue.Refill] = CreateSound("Refill", refill);

        var heal = SoundBuffer(.376f);
        AddVoice(heal, 0, .247f, 392, 392, .18f, .17f, .34f);
        AddVoice(heal, .063f, .241f, 587, 587, .16f, .12f, .31f);
        AddVoice(heal, .129f, .233f, 784, 784, .115f, .16f, .27f);
        AddVoice(heal, .146f, .216f, 1175, 1175, .046f, .11f, .30f);
        battleSounds[(int)BattleCue.Heal] = CreateSound("Heal", heal);

        var dodge = SoundBuffer(.191f);
        AddVoice(dodge, 0, .138f, 160, 260, .19f, .61f, .20f);
        AddVoice(dodge, .02f, .153f, 430, 276, .065f, 1.18f, .28f);
        AddNoise(dodge, .008f, .173f, .56f, .40f, .064f);
        battleSounds[(int)BattleCue.Dodge] = CreateSound("Dodge", dodge);

        var guard = SoundBuffer(.176f);
        AddVoice(guard, 0, .119f, 152, 223, .27f, .42f, .24f);
        AddVoice(guard, .015f, .144f, 529, 527, .13f, .27f, .37f);
        AddNoise(guard, 0, .037f, .15f, .28f, .08f);
        battleSounds[(int)BattleCue.Guard] = CreateSound("Guard", guard);

        var impact = SoundBuffer(.18f);
        AddVoice(impact, 0, .162f, 154, 59, .42f, .52f, .22f);
        AddVoice(impact, 0, .082f, 312, 147, .21f, .63f, .20f);
        AddNoise(impact, 0, .097f, .58f, .36f, .042f);
        battleSounds[(int)BattleCue.Impact] = CreateSound("Impact", impact);

        var block = SoundBuffer(.203f);
        AddVoice(block, 0, .133f, 249, 192, .28f, .51f, .23f);
        AddVoice(block, .005f, .182f, 608, 589, .24f, .56f, .33f);
        AddVoice(block, .008f, .127f, 1012, 941, .076f, .25f, .19f);
        AddNoise(block, 0, .079f, .33f, .34f, .055f);
        battleSounds[(int)BattleCue.Block] = CreateSound("Block", block);

        var won = SoundBuffer(.816f);
        AddVoice(won, 0, .24f, 392, 392, .23f, .32f, .32f);
        AddVoice(won, .104f, .26f, 494, 494, .24f, .25f, .31f);
        AddVoice(won, .216f, .56f, 784, 784, .29f, .20f, .40f);
        AddVoice(won, .216f, .56f, 196, 196, .22f, .21f, .36f);
        AddVoice(won, .233f, .49f, 587, 587, .15f, .16f, .32f);
        AddVoice(won, .25f, .48f, 988, 988, .078f, .10f, .31f);
        AddNoise(won, .216f, .098f, .18f, .23f, .043f);
        victory = CreateSound("Victory", won);

        var lost = SoundBuffer(.747f);
        AddVoice(lost, 0, .258f, 440, 440, .21f, .20f, .30f);
        AddVoice(lost, .123f, .292f, 349, 349, .22f, .18f, .29f);
        AddVoice(lost, .272f, .45f, 294, 294, .21f, .16f, .32f);
        AddVoice(lost, .284f, .424f, 147, 147, .17f, .14f, .31f);
        defeat = CreateSound("Defeat", lost);

        var tied = SoundBuffer(.636f);
        AddVoice(tied, 0, .283f, 392, 392, .21f, .19f, .35f);
        AddVoice(tied, .165f, .434f, 392, 392, .21f, .19f, .35f);
        AddVoice(tied, .171f, .426f, 587, 587, .135f, .15f, .36f);
        AddVoice(tied, .184f, .412f, 294, 294, .11f, .11f, .35f);
        draw = CreateSound("Draw", tied);
    }

    private void PlayTap(bool primary)
    {
        float now = Time.unscaledTime;
        // 直前の操作音にかかわらず決定音を鳴らし、決定音どうしの重なりを抑える。
        float previous = primary ? lastConfirmSoundAt : lastUiSoundAt;
        float interval = primary ? .09f : .045f;
        if (meter.mute || now - previous < interval)
            return;

        meter.PlayOneShot(primary ? confirm : tap, primary ? .75f : .64f);
        lastUiSoundAt = now;
        if (primary)
            lastConfirmSoundAt = now;
    }

    private void PlayStepSound(int step)
    {
        float now = Time.unscaledTime;
        // 速くなぞっても、68 ms の段の音が同時に3つ重ならないようにする。
        if (meter.mute || now - lastUiSoundAt < .036f)
            return;

        meter.PlayOneShot(stepTaps[step], .70f);
        lastUiSoundAt = now;
    }

    private void PlayOpening()
    {
        if (!meter.mute)
            meter.PlayOneShot(opening, .58f);
    }

    private void PlayBattleSounds(int previousIndex, int currentIndex, float now, float playbackSpeed)
    {
        if (meter.mute || currentIndex <= previousIndex || now - lastBattleSoundAt < .072f)
            return;

        var frames = result.Frames;
        BattleCue cue = BattleCue.None;
        BattleElement element = default;
        // フレーム落ちで過ぎた音が、現在の動きに重なって鳴らないようにする。
        for (int i = Mathf.Max(previousIndex + 1, currentIndex - 1); i <= currentIndex; i++)
        {
            BattleFrame previous = frames[i - 1];
            BattleFrame current = frames[i];
            BattleCue playerCue = ActionCue(previous.PlayerAction, current.PlayerAction, previous.Ammo,
                                            current.Ammo, current.PlayerHit);
            BattleCue enemyCue = ActionCue(previous.EnemyAction, current.EnemyAction, previous.EnemyAmmo,
                                           current.EnemyAmmo, current.EnemyHit);
            if (playerCue > cue)
            {
                cue = playerCue;
                element = current.PlayerElement;
            }
            if (enemyCue > cue)
            {
                cue = enemyCue;
                element = current.EnemyElement;
            }
        }

        float interval = playbackSpeed > 1 ? .21f : .13f;
        if (cue == BattleCue.None || cue <= lastBattleCue && now - lastBattleSoundAt < interval)
            return;

        float volume = playbackSpeed > 1 ? .59f : playbackSpeed < 1 ? .67f : .84f;
        AudioClip clip = cue == BattleCue.Launch ? launches[(int)element] : battleSounds[(int)cue];
        meter.PlayOneShot(clip, volume);
        lastBattleCue = cue;
        lastBattleSoundAt = now;
    }

    private static BattleCue ActionCue(BattleAction previous, BattleAction current, int previousAmmo,
                                       int ammo, bool hit)
    {
        if (hit)
            return current == BattleAction.Guard ? BattleCue.Block : BattleCue.Impact;
        if (current == BattleAction.Attack && ammo < previousAmmo)
            return BattleCue.Launch;
        if (current == previous)
            return BattleCue.None;

        switch (current)
        {
        case BattleAction.Guard:
            return BattleCue.Guard;
        case BattleAction.Dodge:
            return BattleCue.Dodge;
        case BattleAction.Heal:
            return BattleCue.Heal;
        case BattleAction.Refill:
            return BattleCue.Refill;
        default:
            return BattleCue.None;
        }
    }

    private void PlayOutcomeSound(int outcome)
    {
        if (!meter.mute)
            meter.PlayOneShot(outcome > 0 ? victory : outcome < 0 ? defeat : draw);
    }

    private static float[] SoundBuffer(float seconds) => new float[Mathf.RoundToInt(seconds * SoundRate)];

    private static void AddVoice(float[] samples, float start, float duration, float from, float to,
                                 float gain, float modulation, float sustain)
    {
        int offset = Mathf.RoundToInt(start * SoundRate);
        int count = Mathf.Min(Mathf.RoundToInt(duration * SoundRate), samples.Length - offset);
        float phase = 0;
        for (int index = 0; index < count; index++)
        {
            float time = (float)index / SoundRate;
            float position = (float)index / count;
            float frequency = Mathf.Lerp(from, to, position * (2 - position));
            phase += frequency * (2 * Mathf.PI / SoundRate);
            float color = modulation * Mathf.Exp(-time * 24);
            float voice = Mathf.Sin(phase + color * Mathf.Sin(phase * 2.03f));
            float attack = Mathf.SmoothStep(0, 1, time / .006f);
            float decay = Mathf.Exp(-position / sustain) * (1 - position);
            samples[offset + index] += voice * gain * attack * decay;
        }
    }

    private static void AddNoise(float[] samples, float start, float duration, float gain, float fastRate,
                                 float slowRate)
    {
        int offset = Mathf.RoundToInt(start * SoundRate);
        int count = Mathf.Min(Mathf.RoundToInt(duration * SoundRate), samples.Length - offset);
        var random = new System.Random(1379 + offset);
        float fast = 0;
        float slow = 0;
        for (int index = 0; index < count; index++)
        {
            float noise = (float)random.NextDouble() * 2 - 1;
            fast += (noise - fast) * fastRate;
            slow += (noise - slow) * slowRate;
            float remaining = 1 - (float)index / count;
            float onset = Mathf.SmoothStep(0, 1, index / (SoundRate * .005f));
            samples[offset + index] += (fast - slow) * gain * onset * remaining * remaining;
        }
    }

    private AudioClip CreateSound(string name, float[] samples)
    {
        float peak = 0;
        foreach (float sample in samples)
            peak = Mathf.Max(peak, Mathf.Abs(sample));

        // 操作音や勝敗音が余韻に重なる分の音量を残す。
        if (peak > .46f)
            for (int i = 0; i < samples.Length; i++)
                samples[i] *= .46f / peak;
        var clip = AudioClip.Create(name, samples.Length, 1, SoundRate, false);
        generatedSounds.Add(clip);
        clip.SetData(samples, 0);
        return clip;
    }

    private void DestroySounds()
    {
        foreach (AudioClip clip in generatedSounds)
            Destroy(clip);
        generatedSounds.Clear();
    }
}
}
