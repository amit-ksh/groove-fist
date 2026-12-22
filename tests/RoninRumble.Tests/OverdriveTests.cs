using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class OverdriveTests
{
    [Fact]
    public void PerfectsChargeMoreThanOtherHitsAndMissesChargeNothing()
    {
        var meter = new OverdriveMeter();
        meter.RecordHit(Judgment.Perfect);
        Assert.Equal(OverdriveMeter.PerfectCharge, meter.Charge, 6);
        meter.RecordHit(Judgment.Good);
        meter.RecordHit(Judgment.Miss);
        Assert.Equal(OverdriveMeter.PerfectCharge + OverdriveMeter.HitCharge, meter.Charge, 6);
    }

    [Fact]
    public void SeventeenPerfectsFillItAndChargeCapsAtFull()
    {
        var meter = new OverdriveMeter();
        for (var hit = 0; hit < 16; hit++)
        {
            meter.RecordHit(Judgment.Perfect);
        }

        Assert.False(meter.IsFull);
        meter.RecordHit(Judgment.Perfect);
        meter.RecordHit(Judgment.Perfect);
        Assert.True(meter.IsFull);
        Assert.Equal(1d, meter.Charge);
    }

    [Fact]
    public void RunsForEightRealSecondsWithoutCharging()
    {
        var meter = Full();
        Assert.True(meter.TryActivate());
        Assert.False(meter.TryActivate());
        meter.RecordHit(Judgment.Perfect);
        Assert.Equal(0d, meter.Charge);
        Assert.False(meter.Tick(4d));
        Assert.Equal(0.5, meter.DisplayFraction, 6);
        Assert.True(meter.Tick(4.5));
        Assert.False(meter.IsActive);
        Assert.False(meter.Tick(1d));
    }

    [Fact]
    public void AMissEndsItAtOnce()
    {
        var meter = Full();
        Assert.False(meter.End());
        meter.TryActivate();
        Assert.True(meter.End());
        Assert.False(meter.IsActive);
        Assert.Equal(0d, meter.DisplayFraction);
    }

    [Fact]
    public void MistakesAreReportedForMissesAndDecoysOnly()
    {
        var state = new RunState();
        var mistakes = 0;
        state.MistakeMade += () => mistakes++;
        state.RecordHit(Judgment.Great, 200);
        state.RecordKill();
        state.LoseLife();
        Assert.Equal(0, mistakes);
        state.RecordMiss();
        state.RecordDecoyStruck();
        Assert.Equal(2, mistakes);
    }

    private static OverdriveMeter Full()
    {
        var meter = new OverdriveMeter();
        while (!meter.IsFull)
        {
            meter.RecordHit(Judgment.Perfect);
        }

        return meter;
    }
}
