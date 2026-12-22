using System;
using System.Buffers.Binary;
using Godot;

namespace PulseRonin.Fx;

internal static class CombatSounds
{
    private const int SampleRate = 44100;
    private const float SlashSeconds = 0.22f;
    private const float FumbleSeconds = 0.13f;

    public static AudioStreamWav Slash()
    {
        var noise = new System.Random(17);
        var air = 0f;
        return Synthesize(SlashSeconds, t =>
        {
            var hiss = noise.NextSingle() * 2f - 1f;
            air += (hiss - air) * 0.32f;
            var swish = air * 0.55f * MathF.Exp(-900f * (t - 0.048f) * (t - 0.048f));
            var snap = 0.42f * MathF.Sin(MathF.Tau * (330f * t - 1400f * t * t)) * MathF.Exp(-42f * t);
            var steel = 0.12f * MathF.Sin(MathF.Tau * 1720f * t) * MathF.Exp(-18f * t);
            return swish + snap + steel;
        });
    }

    public static AudioStreamWav Fumble() => Synthesize(FumbleSeconds, t =>
        0.25f * MathF.Tanh(3f * MathF.Sin(MathF.Tau * (152f * t - 360f * t * t))) * MathF.Exp(-20f * t));

    private static AudioStreamWav Synthesize(float duration, Func<float, float> sample)
    {
        const float fadeSeconds = 0.003f;
        var count = (int)(duration * SampleRate);
        var data = new byte[count * sizeof(short)];
        for (var i = 0; i < count; i++)
        {
            var t = (float)i / SampleRate;
            var fade = MathF.Min(1f, MathF.Min(t, duration - t) / fadeSeconds);
            var pcm = (short)(short.MaxValue * fade * Math.Clamp(sample(t), -1f, 1f));
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i * sizeof(short)), pcm);
        }

        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SampleRate, Data = data };
    }
}