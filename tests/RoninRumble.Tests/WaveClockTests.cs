using System;
using System.Collections.Generic;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class WaveClockTests
{
    [Fact]
    public void AdvanceReportsAWaveOnlyAfterTheFullDuration()
    {
        var clock = new WaveClock();
        var changed = new List<int>();
        clock.WaveChanged += changed.Add;

        clock.Advance(44.9);
        Assert.Equal(1, clock.CurrentWave);
        Assert.Empty(changed);
        Assert.InRange(clock.Progress, 0.997, 0.998);

        clock.Advance(0.1);
        Assert.Equal(2, clock.CurrentWave);
        Assert.Equal(new[] { 2 }, changed);
        Assert.Equal(0d, clock.Progress, 5);
    }

    [Fact]
    public void AdvanceReportsEveryWaveWhenDeltaCrossesMultipleBoundaries()
    {
        var clock = new WaveClock();
        var changed = new List<int>();
        clock.WaveChanged += changed.Add;

        clock.Advance(135);

        Assert.Equal(4, clock.CurrentWave);
        Assert.Equal(new[] { 2, 3, 4 }, changed);
        Assert.Equal(0d, clock.Progress, 5);
    }

    [Fact]
    public void SkipWaveAdvancesImmediatelyAndEmitsTheNewWave()
    {
        var clock = new WaveClock();
        var changed = new List<int>();
        clock.WaveChanged += changed.Add;
        clock.Advance(12);

        clock.SkipWave();

        Assert.Equal(2, clock.CurrentWave);
        Assert.Equal(new[] { 2 }, changed);
        Assert.Equal(0d, clock.Progress, 5);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void AdvanceRejectsInvalidDeltas(double delta)
    {
        var clock = new WaveClock();

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(delta));
    }
}