using System;
using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;
using Xunit;

namespace PulseRonin.Tests;

public sealed class TierTableTests
{
    [Fact]
    public void GetReturnsConfiguredTierSettings()
    {
        var expected = Tier(1, 1f, 2f, 1, 2.5f, 6f, ComboUnlocks.Tap, 0f);
        var table = new TierTable(new[] { expected, Tier(2, 2f, 3f, 2, 2.2f, 5.65f, ComboUnlocks.Tap | ComboUnlocks.Chord, 0f) });

        Assert.Equal(expected, table.Get(1));
    }

    [Fact]
    public void GetExtrapolatesDifficultyAfterTheLastConfiguredTier()
    {
        var table = new TierTable(ConfiguredTiers());

        var tier7 = table.Get(7);
        Assert.Equal(7, tier7.Tier);
        Assert.Equal(6.75f, tier7.BudgetMin, 3);
        Assert.Equal(7.75f, tier7.BudgetMax, 3);
        Assert.Equal(4, tier7.MaxOnScreen);
        Assert.Equal(1.42f, tier7.SpawnInterval, 3);
        Assert.Equal(3.9f, tier7.ApproachTime, 3);
        Assert.Equal(0.25f, tier7.ModifierChance, 3);

        var tier8 = table.Get(8);
        Assert.Equal(5, tier8.MaxOnScreen);
        Assert.Equal(1.34f, tier8.SpawnInterval, 3);
    }

    [Fact]
    public void ExtrapolatedDifficultyHonorsItsUpperAndLowerCaps()
    {
        var table = new TierTable(ConfiguredTiers());

        var settings = table.Get(100);

        Assert.Equal(8, settings.MaxOnScreen);
        Assert.Equal(0.6f, settings.SpawnInterval, 3);
        Assert.Equal(2.2f, settings.ApproachTime, 3);
        Assert.Equal(0.4f, settings.ModifierChance, 3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetRejectsNonPositiveTiers(int tier)
    {
        var table = new TierTable(new[] { Tier(1, 1f, 2f, 1, 2.5f, 6f, ComboUnlocks.Tap, 0f) });

        Assert.Throws<ArgumentOutOfRangeException>(() => table.Get(tier));
    }

    private static TierSettings Tier(
        int tier,
        float budgetMin,
        float budgetMax,
        int maxOnScreen,
        float spawnInterval,
        float approachTime,
        ComboUnlocks unlocks,
        float modifierChance) =>
        new(tier, budgetMin, budgetMax, maxOnScreen, spawnInterval, approachTime, unlocks, modifierChance);

    private static TierSettings[] ConfiguredTiers() =>
    [
        Tier(1, 1f, 2f, 1, 2.5f, 6f, ComboUnlocks.Tap, 0f),
        Tier(2, 2f, 3f, 2, 2.2f, 5.65f, ComboUnlocks.Tap | ComboUnlocks.Chord, 0f),
        Tier(3, 3f, 4f, 3, 2f, 5.3f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold, 0f),
        Tier(4, 4f, 5f, 3, 1.8f, 4.95f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash, 0f),
        Tier(5, 5f, 6f, 4, 1.6f, 4.6f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash | ComboUnlocks.Reverse, 0.15f),
        Tier(6, 6f, 7f, 4, 1.5f, 4.25f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash | ComboUnlocks.Reverse | ComboUnlocks.Mirror | ComboUnlocks.Decoy, 0.2f)
    ];
}