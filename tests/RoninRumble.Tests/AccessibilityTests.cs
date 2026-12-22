using System.Collections.Generic;
using RoninRumble.Core;
using Xunit;

namespace RoninRumble.Tests;

public class AccessibilityTests
{
    private static readonly Dictionary<string, long> Defaults = new() { ["dir_up"] = 87, ["dir_down"] = 83, ["pause"] = 4194305 };

    [Fact]
    public void AccessibilitySettingsRoundTripThroughJson()
    {
        var settings = new GameSettings(0.5, 0.6, 0.7)
        {
            ShakeScale = 0.25, ReduceFlashes = true, AssistMode = true,
            KeyBindings = new Dictionary<string, long> { ["dir_up"] = 73 }
        };

        var restored = GameSettings.FromJson(settings.ToJson());

        Assert.Equal(settings, restored);
        Assert.Equal(73, restored.KeyBindings["dir_up"]);
    }

    [Fact]
    public void EqualityComparesBindingContents()
    {
        var first = new GameSettings { KeyBindings = new Dictionary<string, long> { ["dir_up"] = 73 } };
        var second = new GameSettings { KeyBindings = new Dictionary<string, long> { ["dir_up"] = 73 } };
        var third = new GameSettings { KeyBindings = new Dictionary<string, long> { ["dir_up"] = 74 } };

        Assert.Equal(first, second);
        Assert.NotEqual(first, third);
    }

    [Fact]
    public void BadAccessibilityValuesFallBackSafely()
    {
        // Older files may still carry the removed combo-tag options; they are ignored.
        var settings = GameSettings.FromJson(
            "{\"shakeScale\": 7, \"glyphSize\": \"Huge\", \"highContrast\": true, \"keyBindings\": {\"dir_up\": -3, \"dir_down\": \"x\"}}");

        Assert.Equal(1d, settings.ShakeScale);
        Assert.Empty(settings.KeyBindings);
        Assert.False(settings.AssistMode);
    }

    [Fact]
    public void RebindingStoresOnlyDifferencesFromDefaults()
    {
        var overrides = KeyBindingRules.Assign(new Dictionary<string, long>(), Defaults, "dir_up", 73);
        Assert.Equal(new Dictionary<string, long> { ["dir_up"] = 73 }, overrides);

        Assert.Empty(KeyBindingRules.Assign(overrides, Defaults, "dir_up", 87));
    }

    [Fact]
    public void RebindingToATakenKeySwapsTheTwoActions()
    {
        var overrides = KeyBindingRules.Assign(new Dictionary<string, long>(), Defaults, "dir_up", 83);

        Assert.Equal(83, overrides["dir_up"]);
        Assert.Equal(87, overrides["dir_down"]);
        Assert.Equal(2, overrides.Count);
    }
}
