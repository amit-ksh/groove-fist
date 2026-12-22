using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public class OverdriveTests
{
    [Fact]
    public void FillsEightPercentPerKillAndFifteenForBigCombos()
    {
        var meter = new OverdriveMeter();
        meter.RecordKill(2);
        Assert.Equal(0.08, meter.Charge, 6);
        meter.RecordKill(5);
        Assert.Equal(0.23, meter.Charge, 6);
        meter.RecordKill(0);
        Assert.Equal(0.23, meter.Charge, 6);
    }

    [Fact]
    public void FillsInThirteenPlainKillsAndCapsAtFull()
    {
        var meter = new OverdriveMeter();
        for (var kill = 0; kill < 12; kill++)
        {
            meter.RecordKill(1);
        }

        Assert.False(meter.IsFull);
        Assert.False(meter.TryActivate());
        meter.RecordKill(1);
        meter.RecordKill(1);
        Assert.True(meter.IsFull);
        Assert.Equal(1d, meter.Charge);
    }

    [Fact]
    public void RunsForEightRealSecondsWithoutCharging()
    {
        var meter = Full();
        Assert.True(meter.TryActivate());
        Assert.False(meter.TryActivate());
        Assert.Equal(0d, meter.Charge);
        meter.RecordKill(6);
        Assert.Equal(0d, meter.Charge);
        Assert.False(meter.Tick(4d));
        Assert.Equal(0.5, meter.DisplayFraction, 6);
        Assert.True(meter.Tick(4.5));
        Assert.False(meter.IsActive);
        Assert.False(meter.Tick(1d));
    }

    [Fact]
    public void AWrongKeyEndsItAtOnce()
    {
        var meter = Full();
        Assert.False(meter.End());
        meter.TryActivate();
        Assert.True(meter.End());
        Assert.False(meter.IsActive);
        Assert.Equal(0d, meter.DisplayFraction);
    }

    [Theory]
    [InlineData(ComboUnlocks.Tap, ComboUnlocks.Tap)]
    [InlineData(ComboUnlocks.Tap | ComboUnlocks.Chord, ComboUnlocks.Tap)]
    [InlineData(ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash,
        ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold)]
    [InlineData(ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash | ComboUnlocks.Reverse |
                ComboUnlocks.Mirror | ComboUnlocks.Decoy, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold)]
    public void OverdriveTagsUseOnlyMasteredTypes(ComboUnlocks unlocks, ComboUnlocks expected) =>
        Assert.Equal(expected, MasteredUnlocks.For(unlocks));

    [Fact]
    public void MistakesAreReportedForWrongKeysAndDecoysOnly()
    {
        var state = new RunState();
        var mistakes = 0;
        state.MistakeMade += () => mistakes++;
        state.RecordInput(true);
        state.RecordKill(100);
        state.LoseLife();
        Assert.Equal(0, mistakes);
        state.RecordInput(false);
        state.RecordDecoyStruck();
        Assert.Equal(2, mistakes);
    }

    private static OverdriveMeter Full()
    {
        var meter = new OverdriveMeter();
        for (var kill = 0; kill < 7; kill++)
        {
            meter.RecordKill(5);
        }

        return meter;
    }
}
