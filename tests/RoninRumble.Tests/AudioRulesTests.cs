using RoninRumble.Audio.Core;
using Xunit;

namespace RoninRumble.Tests;

public class AudioRulesTests
{
    [Theory]
    [InlineData(0.0, 3, false, false, false, false, false)]
    [InlineData(0.14, 3, false, false, false, false, false)]
    [InlineData(0.15, 3, false, false, true, false, false)]
    [InlineData(0.35, 3, false, false, true, true, false)]
    [InlineData(0.0, 3, true, false, false, true, false)]
    [InlineData(0.5, 2, false, false, true, true, false)]
    [InlineData(0.7, 3, false, true, true, true, false)]
    [InlineData(0.35, 1, false, false, true, false, true)]
    [InlineData(0.35, 1, true, false, true, false, true)]
    [InlineData(1.0, 0, false, true, true, true, false)]
    public void MusicMixFollowsIntensityLivesAndOverdrive(
        double intensity, int lives, bool overdrive, bool intense, bool drive, bool peak, bool heartbeat) =>
        Assert.Equal(new MusicLayers(intense, drive, peak, heartbeat), MusicMix.For(intensity, lives, overdrive));

    [Fact]
    public void GlyphPitchRisesOneSemitonePerGlyphAndCapsAtAnOctave()
    {
        Assert.Equal(1d, SoundRules.GlyphPitch(0), 6);
        Assert.Equal(1.0594631, SoundRules.GlyphPitch(1), 6);
        Assert.Equal(2d, SoundRules.GlyphPitch(12), 6);
        Assert.Equal(2d, SoundRules.GlyphPitch(30), 6);
        Assert.Equal(1d, SoundRules.GlyphPitch(-4), 6);
    }

    [Fact]
    public void JitterStaysWithinFivePercent()
    {
        Assert.Equal(0.95, SoundRules.Jitter(0d), 6);
        Assert.Equal(1d, SoundRules.Jitter(0.5), 6);
        Assert.Equal(1.05, SoundRules.Jitter(1d), 6);
        Assert.Equal(1.05, SoundRules.Jitter(7d), 6);
    }

    [Theory]
    [InlineData(1, false, SfxId.SlashLight)]
    [InlineData(4, false, SfxId.SlashLight)]
    [InlineData(5, false, SfxId.SlashHeavy)]
    [InlineData(2, true, SfxId.ChordSpin)]
    [InlineData(6, true, SfxId.ChordSpin)]
    public void SlashMatchesTheKill(int glyphs, bool chord, SfxId expected) =>
        Assert.Equal(expected, SoundRules.SlashFor(glyphs, chord));

    [Fact]
    public void PopPolyphonyIsCappedAtFourVoices()
    {
        Assert.Equal(4, SoundRules.MaxVoices(SfxId.EnemyPop));
        Assert.True(SoundRules.MaxVoices(SfxId.SlashLight) > 4);
        Assert.True(SoundRules.IsUi(SfxId.UiBack));
        Assert.False(SoundRules.IsUi(SfxId.KeyCorrect));
    }
}
