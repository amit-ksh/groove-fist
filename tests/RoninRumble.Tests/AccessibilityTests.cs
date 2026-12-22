using System.Collections.Generic;
using RoninRumble.Core;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public class AccessibilityTests
{
    private static readonly Dictionary<string, long> Defaults = new() { ["act_a"] = 74, ["act_b"] = 75, ["pause"] = 4194305 };

    [Fact]
    public void AccessibilitySettingsRoundTripThroughJson()
    {
        var settings = new GameSettings(0.5, 0.6, 0.7)
        {
            ShakeScale = 0.25, ReduceFlashes = true, GlyphSize = GlyphSize.Large, HighContrast = true, AssistMode = true,
            KeyBindings = new Dictionary<string, long> { ["act_a"] = 70 }
        };

        var restored = GameSettings.FromJson(settings.ToJson());

        Assert.Equal(settings, restored);
        Assert.Equal(1.25, restored.GlyphScale);
        Assert.Equal(70, restored.KeyBindings["act_a"]);
    }

    [Fact]
    public void EqualityComparesBindingContents()
    {
        var first = new GameSettings { KeyBindings = new Dictionary<string, long> { ["act_a"] = 70 } };
        var second = new GameSettings { KeyBindings = new Dictionary<string, long> { ["act_a"] = 70 } };
        var third = new GameSettings { KeyBindings = new Dictionary<string, long> { ["act_a"] = 71 } };

        Assert.Equal(first, second);
        Assert.NotEqual(first, third);
    }

    [Fact]
    public void BadAccessibilityValuesFallBackSafely()
    {
        var settings = GameSettings.FromJson("{\"shakeScale\": 7, \"glyphSize\": \"Huge\", \"keyBindings\": {\"act_a\": -3, \"act_b\": \"x\"}}");

        Assert.Equal(1d, settings.ShakeScale);
        Assert.Equal(GlyphSize.Medium, settings.GlyphSize);
        Assert.Empty(settings.KeyBindings);
        Assert.False(settings.AssistMode);
    }

    [Fact]
    public void RebindingStoresOnlyDifferencesFromDefaults()
    {
        var overrides = KeyBindingRules.Assign(new Dictionary<string, long>(), Defaults, "act_a", 70);
        Assert.Equal(new Dictionary<string, long> { ["act_a"] = 70 }, overrides);

        Assert.Empty(KeyBindingRules.Assign(overrides, Defaults, "act_a", 74));
    }

    [Fact]
    public void RebindingToATakenKeySwapsTheTwoActions()
    {
        var overrides = KeyBindingRules.Assign(new Dictionary<string, long>(), Defaults, "act_a", 75);

        Assert.Equal(75, overrides["act_a"]);
        Assert.Equal(74, overrides["act_b"]);
        Assert.Equal(2, overrides.Count);
    }

    [Fact]
    public void TwoLivesLostWithinTwentySecondsEaseTheNextThreeSpawns()
    {
        var assist = new AssistTracker();
        assist.RecordLifeLost(10);
        Assert.Equal(0, assist.NextBudgetReduction());
        assist.RecordLifeLost(31);
        Assert.Equal(0, assist.NextBudgetReduction());
        assist.RecordLifeLost(40);
        Assert.Equal(1, assist.NextBudgetReduction());
        Assert.Equal(1, assist.NextBudgetReduction());
        Assert.Equal(1, assist.NextBudgetReduction());
        Assert.Equal(0, assist.NextBudgetReduction());
    }
}
