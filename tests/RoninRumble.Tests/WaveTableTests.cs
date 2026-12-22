using System;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class WaveTableTests
{
    [Fact]
    public void GetReturnsConfiguredWaveSettings()
    {
        var expected = Wave(1, 1f, 2f, 1, 2.5f, 6f, ComboUnlocks.Tap, 0f);
        var table = new WaveTable(new[] { expected, Wave(2, 2f, 3f, 2, 2.2f, 5.65f, ComboUnlocks.Tap | ComboUnlocks.Chord, 0f) });

        Assert.Equal(expected, table.Get(1));
    }

    [Fact]
    public void GetExtrapolatesDifficultyAfterTheLastConfiguredWave()
    {
        var table = new WaveTable(ConfiguredWaves());

        var wave7 = table.Get(7);
        Assert.Equal(7, wave7.Wave);
        Assert.Equal(6.75f, wave7.BudgetMin, 3);
        Assert.Equal(7.75f, wave7.BudgetMax, 3);
        Assert.Equal(4, wave7.MaxOnScreen);
        Assert.Equal(1.42f, wave7.SpawnInterval, 3);
        Assert.Equal(3.9f, wave7.ApproachTime, 3);
        Assert.Equal(0.25f, wave7.ModifierChance, 3);

        var wave8 = table.Get(8);
        Assert.Equal(5, wave8.MaxOnScreen);
        Assert.Equal(1.34f, wave8.SpawnInterval, 3);
    }

    [Fact]
    public void ExtrapolatedDifficultyHonorsItsUpperAndLowerCaps()
    {
        var table = new WaveTable(ConfiguredWaves());

        var settings = table.Get(100);

        Assert.Equal(8, settings.MaxOnScreen);
        Assert.Equal(0.6f, settings.SpawnInterval, 3);
        Assert.Equal(2.2f, settings.ApproachTime, 3);
        Assert.Equal(0.4f, settings.ModifierChance, 3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetRejectsNonPositiveWaves(int wave)
    {
        var table = new WaveTable(new[] { Wave(1, 1f, 2f, 1, 2.5f, 6f, ComboUnlocks.Tap, 0f) });

        Assert.Throws<ArgumentOutOfRangeException>(() => table.Get(wave));
    }

    private static WaveSettings Wave(
        int wave,
        float budgetMin,
        float budgetMax,
        int maxOnScreen,
        float spawnInterval,
        float approachTime,
        ComboUnlocks unlocks,
        float modifierChance) =>
        new(wave, budgetMin, budgetMax, maxOnScreen, spawnInterval, approachTime, unlocks, modifierChance);

    private static WaveSettings[] ConfiguredWaves() =>
    [
        Wave(1, 1f, 2f, 1, 2.5f, 6f, ComboUnlocks.Tap, 0f),
        Wave(2, 2f, 3f, 2, 2.2f, 5.65f, ComboUnlocks.Tap | ComboUnlocks.Chord, 0f),
        Wave(3, 3f, 4f, 3, 2f, 5.3f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold, 0f),
        Wave(4, 4f, 5f, 3, 1.8f, 4.95f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash, 0f),
        Wave(5, 5f, 6f, 4, 1.6f, 4.6f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash | ComboUnlocks.Reverse, 0.15f),
        Wave(6, 6f, 7f, 4, 1.5f, 4.25f, ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash | ComboUnlocks.Reverse | ComboUnlocks.Mirror | ComboUnlocks.Decoy, 0.2f)
    ];
}