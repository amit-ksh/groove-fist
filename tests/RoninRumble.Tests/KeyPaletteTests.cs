using System;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class KeyPaletteTests
{
    private const float MinimumColorDistance = 0.35f;

    [Fact]
    public void EveryGameKeyHasADistinctColorAndMark()
    {
        var keys = Enum.GetValues<GameKey>();
        var appearances = new KeyAppearance[keys.Length];

        for (var index = 0; index < keys.Length; index++)
        {
            appearances[index] = KeyPalette.Get(keys[index]);
        }

        Assert.Equal(8, appearances.Length);
        for (var first = 0; first < appearances.Length; first++)
        {
            Assert.InRange(appearances[first].ShapeId, 0, 7);
            for (var second = first + 1; second < appearances.Length; second++)
            {
                Assert.True(ColorDistance(appearances[first], appearances[second]) >= MinimumColorDistance);
                Assert.NotEqual(appearances[first].ShapeId, appearances[second].ShapeId);
                Assert.NotEqual(appearances[first].Symbol, appearances[second].Symbol);
            }
        }
    }

    [Fact]
    public void UnknownGameKeyIsRejected()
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

    [Fact]
    public void SymbolScalesStayWithinAReadableRange()
    {
        foreach (var key in System.Enum.GetValues<GameKey>())
        {
            Assert.InRange(KeyPalette.Get(key).SymbolScale, 1f, 2f);
        }
    }
}
