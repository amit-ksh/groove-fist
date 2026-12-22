using System;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class WaveTableTests
{
    private static readonly RhythmWave[] Configured =
    {
        new(1, 128, 8, 1.5, 0, 0, 0, 2),
        new(2, 128, 7, 2, 0, 0, 0.3, 3),
        new(3, 128, 6, 2.5, 0.15, 0, 0.35, 4),
        new(4, 128, 5.5, 3, 0.2, 0, 0.4, 4),
        new(5, 128, 5, 3, 0.25, 0.1, 0.45, 5),
        new(6, 128, 4, 3.5, 0.3, 0.15, 0.5, 6)
    };

    [Fact]
    public void ConfiguredWavesComeBackUnchanged()
    {
        Assert.Equal(Configured[2], new WaveTable(Configured).Get(3));
    }

    [Fact]
    public void LaterWavesRampFromTheLastConfiguredOne()
    {
        var wave8 = new WaveTable(Configured).Get(8);
        Assert.Equal(8, wave8.Wave);
        Assert.Equal(3.5, wave8.ApproachBeats, 6);
        Assert.Equal(4d, wave8.NotesPerBar, 6);
        Assert.Equal(0.4, wave8.OffbeatChance, 6);
        Assert.Equal(0.25, wave8.DoubleChance, 6);
        Assert.Equal(7, wave8.MaxOnScreen);
        Assert.Equal(128d, wave8.Bpm, 6);
    }

    [Fact]
    public void TheRampHonoursItsCaps()
    {
        var far = new WaveTable(Configured).Get(100);
        Assert.Equal(WaveTable.MinApproachBeats, far.ApproachBeats, 6);
        Assert.Equal(WaveTable.MaxNotesPerBar, far.NotesPerBar, 6);
        Assert.Equal(WaveTable.MaxOffbeatChance, far.OffbeatChance, 6);
        Assert.Equal(WaveTable.MaxDoubleChance, far.DoubleChance, 6);
        Assert.Equal(WaveTable.MaxOnScreen, far.MaxOnScreen);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveWavesAreRejected(int wave)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WaveTable(Configured).Get(wave));
    }
}
