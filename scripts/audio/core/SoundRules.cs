using System;

namespace RoninRumble.Audio.Core;

public static class SoundRules
{
    public const int MaxGlyphSemitones = 12;
    public const double PitchJitter = 0.05;
    public const int HeavySlashGlyphs = 5;
    public const int DefaultMaxVoices = 6;
    public const int PopMaxVoices = 4;

    /// <summary>Each correct glyph in a combo plays one semitone above the previous one.</summary>
    public static double GlyphPitch(int clearedGlyphs) =>
        Math.Pow(2d, Math.Clamp(clearedGlyphs, 0, MaxGlyphSemitones) / 12d);

    /// <summary>Maps a uniform sample in [0, 1] to a pitch scale within ±5%.</summary>
    public static double Jitter(double unit) => 1d + (Math.Clamp(unit, 0d, 1d) * 2d - 1d) * PitchJitter;

    public static SfxId SlashFor(int glyphCount, bool hasChord) =>
        hasChord ? SfxId.ChordSpin : glyphCount >= HeavySlashGlyphs ? SfxId.SlashHeavy : SfxId.SlashLight;

    public static int MaxVoices(SfxId id) => id == SfxId.EnemyPop ? PopMaxVoices : DefaultMaxVoices;

    public static bool IsUi(SfxId id) => id is SfxId.UiMove or SfxId.UiSelect or SfxId.UiBack;
}
