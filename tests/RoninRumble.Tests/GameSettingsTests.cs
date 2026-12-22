using System;
using RoninRumble.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class GameSettingsTests
{
    [Fact]
    public void DefaultsUseFullVolume()
    {
        var settings = new GameSettings();

        Assert.Equal(1d, settings.MasterVolume);
        Assert.Equal(1d, settings.MusicVolume);
        Assert.Equal(1d, settings.SfxVolume);
    }

    [Fact]
    public void ConstructorClampsVolumesAndReplacesNonFiniteValuesWithDefaults()
    {
        var settings = new GameSettings(-0.2d, 1.5d, double.NaN);

        Assert.Equal(0d, settings.MasterVolume);
        Assert.Equal(1d, settings.MusicVolume);
        Assert.Equal(1d, settings.SfxVolume);
    }

    [Fact]
    public void JsonRoundTripPreservesVolumes()
    {
        var settings = new GameSettings(0.25d, 0.5d, 0.75d);

        var restored = GameSettings.FromJson(settings.ToJson());

        Assert.Equal(settings, restored);
    }

    [Fact]
    public void MalformedJsonReturnsDefaultSettings()
    {
        Assert.Equal(new GameSettings(), GameSettings.FromJson("not json"));
    }

    [Fact]
    public void PartialJsonUsesDefaultsForMissingVolumes()
    {
        var settings = GameSettings.FromJson("{\"musicVolume\":0.4}");

        Assert.Equal(1d, settings.MasterVolume);
        Assert.Equal(0.4d, settings.MusicVolume);
        Assert.Equal(1d, settings.SfxVolume);
    }

    [Fact]
    public void LinearToDecibelsMapsMuteAndFullVolume()
    {
        Assert.Equal(-80d, GameSettings.LinearToDecibels(0d));
        Assert.Equal(0d, GameSettings.LinearToDecibels(1d));
    }
}