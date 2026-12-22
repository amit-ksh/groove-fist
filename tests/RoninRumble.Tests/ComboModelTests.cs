using RoninRumble.Combos;
using Xunit;
using ComboType = RoninRumble.Combos.Combo;

namespace RoninRumble.Tests;

public sealed class ComboModelTests
{
    [Fact]
    public void HasChordFindsAChordInAnyPhase()
    {
        var taps = new ComboType(new[] { new ComboPhase(new ComboElement[] { new Tap(GameKey.A), new Hold(GameKey.B, 0.6f) }) },
            ComboModifier.None, false);
        var chordInSecondPhase = new ComboType(
            new[]
            {
                new ComboPhase(new ComboElement[] { new Tap(GameKey.A) }),
                new ComboPhase(new ComboElement[] { new Chord(new[] { GameKey.B, GameKey.C }) })
            },
            ComboModifier.None,
            false);

        Assert.False(taps.HasChord);
        Assert.True(chordInSecondPhase.HasChord);
    }

    [Fact]
    public void ExpectedInputsReversesElementsWithoutReorderingPhases()
    {
        var combo = new ComboType(
            new[]
            {
                new ComboPhase(new ComboElement[] { new Tap(GameKey.A), new Tap(GameKey.B) }),
                new ComboPhase(new ComboElement[] { new Tap(GameKey.C) })
            },
            ComboModifier.Reverse,
            false);

        var expected = combo.ExpectedInputs();

        Assert.Equal(new ComboElement[] { new Tap(GameKey.B), new Tap(GameKey.A) }, expected[0].Elements);
        Assert.Equal(new ComboElement[] { new Tap(GameKey.C) }, expected[1].Elements);
    }

    [Fact]
    public void ExpectedInputsCombinesReverseAndMirrorAcrossKeys()
    {
        var combo = new ComboType(
            new[]
            {
                new ComboPhase(new ComboElement[]
                {
                    new Tap(GameKey.A),
                    new Tap(GameKey.Left),
                    new Chord(new[] { GameKey.B, GameKey.Up })
                })
            },
            ComboModifier.Reverse | ComboModifier.Mirror,
            false);

        var expected = combo.ExpectedInputs()[0].Elements;

        var chord = Assert.IsType<Chord>(expected[0]);
        Assert.Equal(new[] { GameKey.C, GameKey.Up }, chord.Keys);
        Assert.Equal(new Tap(GameKey.Right), expected[1]);
        Assert.Equal(new Tap(GameKey.D), expected[2]);
    }

    [Fact]
    public void GlyphCountCountsActionGlyphsAcrossAllPhases()
    {
        var combo = new ComboType(
            new[]
            {
                new ComboPhase(new ComboElement[]
                {
                    new Tap(GameKey.A),
                    new Chord(new[] { GameKey.A, GameKey.B }),
                    new Hold(GameKey.C, 0.6f),
                    new Mash(GameKey.D, 5)
                }),
                new ComboPhase(new ComboElement[] { new Tap(GameKey.Up) })
            },
            ComboModifier.None,
            false);

        Assert.Equal(6, combo.GlyphCount);
    }

    [Fact]
    public void GlyphCountCountsMashAsOneGlyph()
    {
        var combo = new ComboType(
            new[] { new ComboPhase(new ComboElement[] { new Mash(GameKey.A, 5) }) },
            ComboModifier.None,
            false);

        Assert.Equal(1, combo.GlyphCount);
    }
}