using System;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;
using Xunit;

namespace RoninRumble.Tests;

public sealed class KeyPaletteTests
{
    private const float MinimumColorDistance = 0.35f;

    [Fact]
    public void EveryDirectionHasADistinctColourAndArrow()
    {
        var keys = Enum.GetValues<GameKey>();
        Assert.Equal(4, keys.Length);
        for (var first = 0; first < keys.Length; first++)
        {
            for (var second = first + 1; second < keys.Length; second++)
            {
                var a = KeyPalette.Get(keys[first]);
                var b = KeyPalette.Get(keys[second]);
                Assert.True(ColorDistance(a, b) >= MinimumColorDistance, $"{keys[first]} and {keys[second]} look alike.");
                Assert.NotEqual(a.Symbol, b.Symbol);
            }
        }
    }

    [Fact]
    public void UnknownKeysAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KeyPalette.Get((GameKey)99));
    }

    private static float ColorDistance(KeyAppearance first, KeyAppearance second)
    {
        var red = first.Red - second.Red;
        var green = first.Green - second.Green;
        var blue = first.Blue - second.Blue;
        return MathF.Sqrt(red * red + green * green + blue * blue);
    }
}
