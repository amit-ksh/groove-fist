using System;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class DifficultyCurveTests
{
    private const ComboUnlocks TapChord = ComboUnlocks.Tap | ComboUnlocks.Chord;

    [Fact]
    public void SampleAtAStageReturnsThatStage()
    {
        var curve = Curve();

        Assert.Equal(Settings(1f, 2f, 2, 1f, 6f, ComboUnlocks.Tap, 0f), curve.Sample(0d));
        Assert.Equal(Settings(4f, 6f, 5, 0.4f, 3.4f, TapChord, 0.3f), curve.Sample(100d));
    }

    [Fact]
    public void SampleBetweenStagesRisesSmoothly()
    {
        var halfway = Curve().Sample(25d);

        Assert.Equal(1.5f, halfway.BudgetMin, 3);
        Assert.Equal(2.5f, halfway.BudgetMax, 3);
        Assert.Equal(0.9f, halfway.RespawnDelay, 3);
        Assert.Equal(5.5f, halfway.ApproachTime, 3);
        Assert.Equal(0.05f, halfway.ModifierChance, 3);
    }

    [Fact]
    public void PopulationAndUnlocksStepUpOnlyWhenAStageIsReached()
    {
        var curve = Curve();

        var justBefore = curve.Sample(49.9d);
        Assert.Equal(2, justBefore.Population);
        Assert.Equal(ComboUnlocks.Tap, justBefore.Unlocks);
        Assert.Equal(0, curve.StageAt(49.9d));

        var reached = curve.Sample(50d);
        Assert.Equal(3, reached.Population);
        Assert.Equal(TapChord, reached.Unlocks);
        Assert.Equal(1, curve.StageAt(50d));
    }

    [Fact]
    public void TheLastStageIsACeilingThatNeverGetsHarder()
    {
        var curve = Curve();

        Assert.Equal(curve.Sample(100d), curve.Sample(10_000d));
        Assert.Equal(1d, curve.Intensity(100d));
        Assert.Equal(1d, curve.Intensity(10_000d));
        Assert.Equal(0.5d, curve.Intensity(50d));
        Assert.Equal(0d, curve.Intensity(0d));
    }

    [Fact]
    public void StagesMustStartAtZeroAndRunForward()
    {
        var first = new DifficultyStage(0d, Settings(1f, 2f, 2, 1f, 6f, ComboUnlocks.Tap, 0f), new[] { "Gremlin" });
        var late = first with { AtSeconds = 5d };

        Assert.Throws<ArgumentException>(() => new DifficultyCurve(Array.Empty<DifficultyStage>()));
        Assert.Throws<ArgumentException>(() => new DifficultyCurve(new[] { late }));
        Assert.Throws<ArgumentException>(() => new DifficultyCurve(new[] { first, first }));
        Assert.Throws<ArgumentException>(() => new DifficultyCurve(new[] { first, late, late }));
    }

    private static DifficultyCurve Curve() => new(new[]
    {
        new DifficultyStage(0d, Settings(1f, 2f, 2, 1f, 6f, ComboUnlocks.Tap, 0f), new[] { "Gremlin" }),
        new DifficultyStage(50d, Settings(2f, 3f, 3, 0.8f, 5f, TapChord, 0.1f), new[] { "Gremlin", "Dasher" }),
        new DifficultyStage(100d, Settings(4f, 6f, 5, 0.4f, 3.4f, TapChord, 0.3f), new[] { "Gremlin", "Dasher" })
    });

    private static DifficultySettings Settings(
        float budgetMin,
        float budgetMax,
        int population,
        float respawnDelay,
        float approachTime,
        ComboUnlocks unlocks,
        float modifierChance) =>
        new(budgetMin, budgetMax, population, respawnDelay, approachTime, unlocks, modifierChance);
}
