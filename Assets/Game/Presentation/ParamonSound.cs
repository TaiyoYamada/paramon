using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const int SoundRate = 44100;
    private AudioClip confirm;
    private AudioClip stepTap;
    private AudioClip defeat;

    private void LoadSounds()
    {
        var tap = new float[SoundRate * 12 / 100];
        AddTone(tap, 0, .076f, 465, 344, .18f, .23f);
        AddTone(tap, .011f, .088f, 703, 651, .057f, .16f);
        AddNoise(tap, 0, .043f, .15f, .27f, .07f);
        click = CreateSound("Tap", tap);

        var accepted = new float[SoundRate * 26 / 100];
        AddTone(accepted, 0, .10f, 369.99f, 369.99f, .16f, .22f);
        AddTone(accepted, .052f, .166f, 554.37f, 554.37f, .18f, .20f);
        AddTone(accepted, .065f, .161f, 739.99f, 739.99f, .068f, .12f);
        AddNoise(accepted, 0, .042f, .1f, .22f, .08f);
        confirm = CreateSound("Confirm", accepted);

        var notch = new float[SoundRate * 7 / 100];
        AddTone(notch, 0, .048f, 620, 520, .11f, .15f);
        AddNoise(notch, .001f, .029f, .10f, .23f, .08f);
        stepTap = CreateSound("Notch", notch);

        var impact = new float[SoundRate * 24 / 100];
        AddTone(impact, 0, .176f, 126, 51, .33f, .24f);
        AddTone(impact, 0, .105f, 260, 150, .14f, .31f);
        AddNoise(impact, 0, .079f, .38f, .44f, .075f);
        AddNoise(impact, .025f, .184f, .15f, .075f, .016f);
        attack = CreateSound("Impact", impact);

        var victory = new float[SoundRate * 74 / 100];
        AddTone(victory, 0, .26f, 392, 392, .16f, .26f);
        AddTone(victory, .095f, .28f, 493.88f, 493.88f, .165f, .22f);
        AddTone(victory, .194f, .52f, 587.33f, 587.33f, .21f, .26f);
        AddTone(victory, .194f, .54f, 196, 196, .12f, .17f);
        AddTone(victory, .229f, .46f, 783.99f, 783.99f, .10f, .12f);
        AddNoise(victory, .194f, .22f, .065f, .19f, .06f);
        finish = CreateSound("Victory", victory);

        var setback = new float[SoundRate * 66 / 100];
        AddTone(setback, 0, .28f, 392, 390, .15f, .22f);
        AddTone(setback, .132f, .39f, 293.66f, 292, .17f, .16f);
        AddTone(setback, .147f, .46f, 196, 196, .146f, .15f);
        AddTone(setback, .188f, .42f, 392, 390, .046f, .06f);
        AddNoise(setback, .13f, .174f, .054f, .17f, .045f);
        defeat = CreateSound("Defeat", setback);
    }

    private static void AddTone(float[] samples, float start, float duration, float from, float to,
                                float gain, float harmonics)
    {
        int offset = Mathf.RoundToInt(start * SoundRate);
        int count = Mathf.Min(Mathf.RoundToInt(duration * SoundRate), samples.Length - offset);
        float phase = 0;
        for (int index = 0; index < count; index++)
        {
            float position = (float)index / count;
            float time = (float)index / SoundRate;
            float frequency = Mathf.Lerp(from, to, position * (2 - position));
            phase += frequency * (2 * Mathf.PI / SoundRate);
            float partials = harmonics * Mathf.Exp(-time * 15);
            float voice = Mathf.Sin(phase) + partials * (Mathf.Sin(phase * 2) + .38f * Mathf.Sin(phase * 3));
            float onset = Mathf.SmoothStep(0, 1, time / .007f);
            float decay = Mathf.Exp(-position * 3.1f) * (1 - position);
            samples[offset + index] += voice * gain * onset * decay;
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
            float onset = Mathf.Clamp01(index / (SoundRate * .0025f));
            samples[offset + index] += (fast - slow) * gain * onset * remaining * remaining;
        }
    }

    private static AudioClip CreateSound(string name, float[] samples)
    {
        var clip = AudioClip.Create(name, samples.Length, 1, SoundRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
}
