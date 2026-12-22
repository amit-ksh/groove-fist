using System;

namespace RoninRumble.Audio.Core;

public static class SoundRules
{
    public const int MaxGlyphSemitones = 12;
    public const double PitchJitter = 0.05;
    public const int DefaultMaxVoices = 6;
    public const int PopMaxVoices = 4;

    /// <summary>Each hit in a streak plays one semitone above the previous one, up to an octave.</summary>
    public static double GlyphPitch(int clearedGlyphs) =>
        Math.Pow(2d, Math.Clamp(clearedGlyphs, 0, MaxGlyphSemitones) / 12d);

    /// <summary>Maps a uniform sample in [0, 1] to a pitch scale within ±5%.</summary>
    public static double Jitter(double unit) => 1d + (Math.Clamp(unit, 0d, 1d) * 2d - 1d) * PitchJitter;

    /// <summary>Diagonal strikes spin; a Perfect or a finishing blow on a heavy hits hard; the rest are light.</summary>
    public static SfxId SlashFor(bool heavy, bool diagonal) =>
        diagonal ? SfxId.ChordSpin : heavy ? SfxId.SlashHeavy : SfxId.SlashLight;

    public static int MaxVoices(SfxId id) => id == SfxId.EnemyPop ? PopMaxVoices : DefaultMaxVoices;

    public static bool IsUi(SfxId id) => id is SfxId.UiMove or SfxId.UiSelect or SfxId.UiBack;
}
