using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RoninRumble.Combos;
using Xunit;
using ComboType = RoninRumble.Combos.Combo;

namespace RoninRumble.Tests;

public sealed class ComboGeneratorTests
{
    [Fact]
    public void SameSeedProducesTheSameComboSequence()
    {
        var settings = Settings(5f, 6f, AllUnlocked, 0.3f);
        var first = new ComboGenerator(1234, true);
        var second = new ComboGenerator(1234, true);

        for (var index = 0; index < 64; index++)
        {
            Assert.Equal(Signature(first.Next(settings, 2)), Signature(second.Next(settings, 2)));
        }
    }

    [Fact]
    public void DifferentSeedsProduceDifferentComboSequences()
    {
        var settings = Settings(5f, 7f, AllUnlocked, 0.3f);
        var first = new ComboGenerator(1234, true);
        var second = new ComboGenerator(5678, true);
        var differs = false;

        for (var index = 0; index < 32; index++)
        {
            differs |= Signature(first.Next(settings, 2)) != Signature(second.Next(settings, 2));
        }

        Assert.True(differs);
    }

    [Fact]
    public void GeneratedComboCostNeverExceedsTheWaveBudget()
    {
        var settings = Settings(6f, 8f, AllUnlocked, 0.4f);

        for (ulong seed = 0; seed < 100; seed++)
        {
            var combo = new ComboGenerator(seed, true).Next(settings, 1);

            Assert.InRange(ComboGenerator.CostOf(combo), 1, (int)settings.BudgetMax);
        }
    }

    [Fact]
    public void IntegerBudgetRangeIncludesItsUpperEndpoint()
    {
        var settings = Settings(1f, 2f, ComboUnlocks.Tap, 0f);
        var costs = new HashSet<int>();

        for (ulong seed = 0; seed < 64; seed++)
        {
            costs.Add(ComboGenerator.CostOf(new ComboGenerator(seed, true).Next(settings, 1)));
        }

        Assert.Contains(1, costs);
        Assert.Contains(2, costs);
    }

    [Fact]
    public void GeneratorDoesNotUseLockedElementTypesOrModifiers()
    {
        var settings = Settings(8f, 8f, ComboUnlocks.Tap | ComboUnlocks.Chord, 1f);
        var generator = new ComboGenerator(25, true);

        for (var index = 0; index < 64; index++)
        {
            var combo = generator.Next(settings, 1);
            AssertAllowed(combo, ComboUnlocks.Tap | ComboUnlocks.Chord);
            Assert.Equal(ComboModifier.None, combo.Modifier);
        }
    }

    [Fact]
    public void GeneratedPhasesStayWithinSixGlyphs()
    {
        var settings = Settings(15f, 15f, AllUnlocked, 0.4f);
        var combo = new ComboGenerator(91, true).Next(settings, 4);

        Assert.Equal(4, combo.Phases.Count);
        foreach (var phase in combo.Phases)
        {
            var glyphs = 0;
            foreach (var element in phase.Elements)
            {
                glyphs += element is Chord chord ? chord.Keys.Count : 1;
            }

            Assert.InRange(glyphs, 1, 6);
        }
    }

    [Fact]
    public void GeneratedChordsHaveTwoDistinctNonOpposingKeys()
    {
        var settings = Settings(12f, 12f, AllUnlocked, 0f);
        var generator = new ComboGenerator(42, true);

        for (var index = 0; index < 128; index++)
        {
            var combo = generator.Next(settings, 1);
            foreach (var phase in combo.Phases)
            {
                foreach (var chord in phase.Elements.OfType<Chord>())
                {
                    Assert.Equal(2, chord.Keys.Count);
                    Assert.NotEqual(chord.Keys[0], chord.Keys[1]);
                    Assert.False(AreOpposing(chord.Keys[0], chord.Keys[1]));
                }
            }
        }
    }

    [Fact]
    public void HoldOrMashNeverRepeatsThePreviousElementKey()
    {
        var settings = Settings(12f, 12f, AllUnlocked, 0f);
        var generator = new ComboGenerator(654, true);

        for (var index = 0; index < 128; index++)
        {
            var combo = generator.Next(settings, 1);
            foreach (var phase in combo.ExpectedInputs())
            {
                for (var elementIndex = 1; elementIndex < phase.Elements.Count; elementIndex++)
                {
                    var previousKeys = KeysOf(phase.Elements[elementIndex - 1]);
                    var current = phase.Elements[elementIndex];
                    if (current is Hold hold)
                    {
                        Assert.DoesNotContain(hold.Key, previousKeys);
                    }
                    else if (current is Mash mash)
                    {
                        Assert.DoesNotContain(mash.Key, previousKeys);
                    }
                }
            }
        }
    }

    [Fact]
    public void FirstKeyAvoidsActiveKeysWhenAnUnusedKeyExists()
    {
        var settings = Settings(5f, 6f, AllUnlocked, 0.2f);
        var activeKeys = new HashSet<GameKey>
        {
            GameKey.Up, GameKey.Down, GameKey.Left, GameKey.Right,
            GameKey.A, GameKey.B, GameKey.C
        };

        for (ulong seed = 0; seed < 32; seed++)
        {
            var combo = new ComboGenerator(seed, true).Next(settings, 1, activeFirstKeys: activeKeys);
            var firstElement = combo.ExpectedInputs()[0].Elements[0];

            Assert.DoesNotContain(KeysOf(firstElement)[0], activeKeys);
        }
    }

    [Fact]
    public void EveryPhaseOfAMultiPhaseComboAvoidsActiveKeys()
    {
        var settings = Settings(6f, 9f, AllUnlocked, 0.3f);
        var activeKeys = new HashSet<GameKey> { GameKey.Up, GameKey.A, GameKey.Left };

        for (ulong seed = 0; seed < 64; seed++)
        {
            var combo = new ComboGenerator(seed, true).Next(settings, 3, activeFirstKeys: activeKeys);
            foreach (var phase in combo.ExpectedInputs())
            {
                Assert.DoesNotContain(KeysOf(phase.Elements[0])[0], activeKeys);
            }
        }
    }

    [Fact]
    public void GeneratorReturnsAComboEvenWhenEveryFirstKeyIsActive()
    {
        var allKeysActive = new HashSet<GameKey>(Enum.GetValues<GameKey>());
        var settings = Settings(1f, 2f, ComboUnlocks.Tap, 0f);

        var combo = new ComboGenerator(7, true).Next(settings, 1, activeFirstKeys: allKeysActive);

        Assert.Single(combo.Phases);
        Assert.NotEmpty(combo.Phases[0].Elements);
    }

    [Fact]
    public void ModifierCanOnlyBeAppliedWhenItIsUnlocked()
    {
        var settings = Settings(5f, 6f, ComboUnlocks.Tap | ComboUnlocks.Reverse, 1f);
        var generator = new ComboGenerator(19, true);

        for (var index = 0; index < 32; index++)
        {
            var combo = generator.Next(settings, 1);
            Assert.True(combo.Modifier is ComboModifier.None or ComboModifier.Reverse);
        }
    }

    [Fact]
    public void DecoyFlagIsPreserved()
    {
        var settings = Settings(3f, 4f, AllUnlocked, 0f);

        var combo = new ComboGenerator(101, true).Next(settings, 1, isDecoy: true);

        Assert.True(combo.IsDecoy);
    }

    [Fact]
    public void TeachingComboContainsTheRequestedNewElement()
    {
        var combo = new ComboGenerator(12, true).NextTeaching(ComboUnlocks.Hold);

        Assert.IsType<Hold>(Assert.Single(combo.Phases[0].Elements));
    }

    private const ComboUnlocks AllUnlocked = ComboUnlocks.Tap | ComboUnlocks.Chord |
        ComboUnlocks.Hold | ComboUnlocks.Mash | ComboUnlocks.Reverse | ComboUnlocks.Mirror | ComboUnlocks.Decoy;

    private static DifficultySettings Settings(
        float budgetMin,
        float budgetMax,
        ComboUnlocks unlocks,
        float modifierChance) =>
        new(budgetMin, budgetMax, 8, 1f, 6f, unlocks, modifierChance);

    private static void AssertAllowed(ComboType combo, ComboUnlocks unlocks)
    {
        foreach (var phase in combo.Phases)
        {
            foreach (var element in phase.Elements)
            {
                Assert.True(element switch
                {
                    Tap => (unlocks & ComboUnlocks.Tap) != 0,
                    Chord => (unlocks & ComboUnlocks.Chord) != 0,
                    Hold => (unlocks & ComboUnlocks.Hold) != 0,
                    Mash => (unlocks & ComboUnlocks.Mash) != 0,
                    _ => false
                });
            }
        }

        Assert.True(combo.Modifier switch
        {
            ComboModifier.None => true,
            ComboModifier.Reverse => (unlocks & ComboUnlocks.Reverse) != 0,
            ComboModifier.Mirror => (unlocks & ComboUnlocks.Mirror) != 0,
            _ => false
        });
    }

    private static bool AreOpposing(GameKey first, GameKey second) =>
        (first, second) is (GameKey.Up, GameKey.Down) or (GameKey.Down, GameKey.Up) or
            (GameKey.Left, GameKey.Right) or (GameKey.Right, GameKey.Left);

    private static IReadOnlyList<GameKey> KeysOf(ComboElement element) => element switch
    {
        Tap tap => new[] { tap.Key },
        Chord chord => chord.Keys,
        Hold hold => new[] { hold.Key },
        Mash mash => new[] { mash.Key },
        _ => Array.Empty<GameKey>()
    };

    private static string Signature(ComboType combo)
    {
        var builder = new StringBuilder();
        builder.Append((int)combo.Modifier).Append(':').Append(combo.IsDecoy).Append('|');
        foreach (var phase in combo.Phases)
        {
            foreach (var element in phase.Elements)
            {
                builder.Append(element switch
                {
                    Tap tap => $"T{(int)tap.Key}",
                    Chord chord => $"C{(int)chord.Keys[0]}-{(int)chord.Keys[1]}",
                    Hold hold => $"H{(int)hold.Key}:{hold.Seconds}",
                    Mash mash => $"M{(int)mash.Key}:{mash.Count}",
                    _ => throw new InvalidOperationException()
                }).Append(',');
            }

            builder.Append(';');
        }

        return builder.ToString();
    }
}