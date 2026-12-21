using System;
using System.Collections.Generic;
using PulseRonin.Gameplay.Core;
using Xunit;

namespace PulseRonin.Tests;

public sealed class TierClockTests
{
    [Fact]
    public void AdvanceReportsATierOnlyAfterTheFullDuration()
    {
        var clock = new TierClock();
        var changed = new List<int>();
        clock.TierChanged += changed.Add;

        clock.Advance(44.9);
        Assert.Equal(1, clock.CurrentTier);
        Assert.Empty(changed);
        Assert.InRange(clock.Progress, 0.997, 0.998);

        clock.Advance(0.1);
        Assert.Equal(2, clock.CurrentTier);
        Assert.Equal(new[] { 2 }, changed);
        Assert.Equal(0d, clock.Progress, 5);
    }

    [Fact]
    public void AdvanceReportsEveryTierWhenDeltaCrossesMultipleBoundaries()
    {
        var clock = new TierClock();
        var changed = new List<int>();
        clock.TierChanged += changed.Add;

        clock.Advance(135);

        Assert.Equal(4, clock.CurrentTier);
        Assert.Equal(new[] { 2, 3, 4 }, changed);
        Assert.Equal(0d, clock.Progress, 5);
    }

    [Fact]
    public void SkipTierAdvancesImmediatelyAndEmitsTheNewTier()
    {
        var clock = new TierClock();
        var changed = new List<int>();
        clock.TierChanged += changed.Add;
        clock.Advance(12);

        clock.SkipTier();

        Assert.Equal(2, clock.CurrentTier);
        Assert.Equal(new[] { 2 }, changed);
        Assert.Equal(0d, clock.Progress, 5);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void AdvanceRejectsInvalidDeltas(double delta)
    {
        var clock = new TierClock();

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(delta));
    }
}