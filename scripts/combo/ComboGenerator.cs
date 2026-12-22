using System;
using System.Collections.Generic;

namespace RoninRumble.Combos;

public sealed class ComboGenerator
{
    private const int MaximumGenerationAttempts = 32;
    private const int MaximumGlyphsPerPhase = 6;
    private const float HoldDurationSeconds = 0.6f;
    private readonly Random _random;

    public ComboGenerator(ulong seed, bool keyboardMode)
        : this(new Random(unchecked((int)(seed ^ (seed >> 32)))), keyboardMode)
    {
    }

    public ComboGenerator(Random random, bool keyboardMode)
    {
        ArgumentNullException.ThrowIfNull(random);
        _ = keyboardMode;
        _random = random;
    }

    public Combo Next(
        in DifficultySettings settings,
        int phases = 1,
        bool isDecoy = false,
        IReadOnlySet<GameKey>? activeFirstKeys = null)
    {
        if (phases < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(phases));
        }

        var budget = RollBudget(settings);
        if (budget < phases)
        {
            throw new ArgumentException("The combo budget must cover at least one input per phase.", nameof(settings));
        }

        for (var attempt = 0; attempt < MaximumGenerationAttempts; attempt++)
        {
            var combo = Generate(settings, budget, phases, isDecoy);
            if (activeFirstKeys is null || activeFirstKeys.Count == 0 || !StartsAnyPhaseWith(combo, activeFirstKeys))
            {
                return combo;
            }
        }

        return CreateFallback(phases, isDecoy, activeFirstKeys);
    }

    public Combo NextTeaching(
        ComboUnlocks kind,
        int phases = 1,
        bool isDecoy = false,
        IReadOnlySet<GameKey>? activeFirstKeys = null)
    {
        if (phases < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(phases));
        }

        ComboElement element = CreateTeachingElement(kind);
        for (var attempt = 0; attempt < MaximumGenerationAttempts &&
             activeFirstKeys is not null && activeFirstKeys.Contains(GetFirstKey(element)); attempt++)
        {
            element = CreateTeachingElement(kind);
        }

        var result = new ComboPhase[phases];
        result[0] = new ComboPhase(new[] { element });
        for (var index = 1; index < result.Length; index++)
        {
            result[index] = new ComboPhase(new ComboElement[] { new Tap(FindInactiveKey(activeFirstKeys)) });
        }

        return new Combo(result, ComboModifier.None, isDecoy);
    }

    public static int CostOf(Combo combo)
    {
        ArgumentNullException.ThrowIfNull(combo);
        var cost = 0;
        foreach (var phase in combo.Phases)
        {
            foreach (var element in phase.Elements)
            {
                cost = checked(cost + element.Cost);
            }
        }

        if ((combo.Modifier & ComboModifier.Reverse) != 0)
        {
            cost = checked(cost + 2);
        }

        if ((combo.Modifier & ComboModifier.Mirror) != 0)
        {
            cost = checked(cost + 3);
        }

        return cost;
    }

    private Combo Generate(DifficultySettings settings, float budget, int phaseCount, bool isDecoy)
    {
        var modifier = ChooseModifier(settings, budget, phaseCount, out var modifierCost);
        var remainingBudget = budget - modifierCost;
        var phases = new ComboPhase[phaseCount];

        for (var phaseIndex = 0; phaseIndex < phaseCount; phaseIndex++)
        {
            var remainingPhases = phaseCount - phaseIndex - 1;
            var phaseBudget = remainingBudget - remainingPhases;
            var elements = new List<ComboElement>();
            var glyphCount = 0;
            IReadOnlyList<GameKey> previousKeys = Array.Empty<GameKey>();

            while (phaseBudget >= 1f && glyphCount < MaximumGlyphsPerPhase)
            {
                var candidates = GetAvailableTypes(settings.Unlocks, phaseBudget, glyphCount);
                if (candidates.Count == 0)
                {
                    break;
                }

                var element = CreateElement(ChooseType(candidates, settings.Unlocks), previousKeys);
                elements.Add(element);
                glyphCount += GetGlyphCount(element);
                phaseBudget -= element.Cost;
                previousKeys = GetKeys(element);
            }

            if (elements.Count == 0)
            {
                elements.Add(new Tap(RandomKey()));
                phaseBudget -= 1f;
            }

            var spent = remainingBudget - remainingPhases - phaseBudget;
            remainingBudget -= spent;
            phases[phaseIndex] = new ComboPhase(elements);
        }

        return new Combo(phases, modifier, isDecoy);
    }

    private Combo CreateFallback(
        int phaseCount,
        bool isDecoy,
        IReadOnlySet<GameKey>? activeFirstKeys)
    {
        // One tap per phase, each on a key no other enemy starts a phase with (random once all eight are taken).
        var phases = new ComboPhase[phaseCount];
        for (var index = 0; index < phases.Length; index++)
        {
            phases[index] = new ComboPhase(new ComboElement[] { new Tap(FindInactiveKey(activeFirstKeys)) });
        }

        return new Combo(phases, ComboModifier.None, isDecoy);
    }

    private ComboModifier ChooseModifier(DifficultySettings settings, float budget, int phaseCount, out int cost)
    {
        cost = 0;
        if (_random.NextDouble() >= settings.ModifierChance)
        {
            return ComboModifier.None;
        }

        var choices = new List<ComboModifier>(2);
        if ((settings.Unlocks & ComboUnlocks.Reverse) != 0)
        {
            choices.Add(ComboModifier.Reverse);
        }

        if ((settings.Unlocks & ComboUnlocks.Mirror) != 0)
        {
            choices.Add(ComboModifier.Mirror);
        }

        if (choices.Count == 0)
        {
            return ComboModifier.None;
        }

        var selected = choices[_random.Next(choices.Count)];
        var selectedCost = selected == ComboModifier.Reverse ? 2 : 3;
        if (budget - selectedCost < phaseCount)
        {
            return ComboModifier.None;
        }

        cost = selectedCost;
        return selected;
    }

    private List<ComboUnlocks> GetAvailableTypes(ComboUnlocks unlocks, float budget, int glyphCount)
    {
        var available = new List<ComboUnlocks>(4);
        AddIfAvailable(available, ComboUnlocks.Tap, unlocks, budget, glyphCount);
        AddIfAvailable(available, ComboUnlocks.Chord, unlocks, budget, glyphCount);
        AddIfAvailable(available, ComboUnlocks.Hold, unlocks, budget, glyphCount);
        AddIfAvailable(available, ComboUnlocks.Mash, unlocks, budget, glyphCount);
        return available;
    }

    private static void AddIfAvailable(
        List<ComboUnlocks> available,
        ComboUnlocks type,
        ComboUnlocks unlocks,
        float budget,
        int glyphCount)
    {
        if ((unlocks & type) == 0 || budget < GetCost(type) || glyphCount + GetGlyphCount(type) > MaximumGlyphsPerPhase)
        {
            return;
        }

        available.Add(type);
    }

    private ComboUnlocks ChooseType(List<ComboUnlocks> available, ComboUnlocks unlocks)
    {
        var newest = (unlocks & ComboUnlocks.Mash) != 0 ? ComboUnlocks.Mash :
            (unlocks & ComboUnlocks.Hold) != 0 ? ComboUnlocks.Hold :
            (unlocks & ComboUnlocks.Chord) != 0 ? ComboUnlocks.Chord : ComboUnlocks.Tap;

        if (available.Count == 1 || !available.Contains(newest) || _random.NextDouble() >= 0.4)
        {
            var nonNewestCount = 0;
            foreach (var candidate in available)
            {
                if (candidate != newest)
                {
                    nonNewestCount++;
                }
            }

            if (nonNewestCount == 0)
            {
                return available[_random.Next(available.Count)];
            }

            var selection = _random.Next(nonNewestCount);
            foreach (var candidate in available)
            {
                if (candidate == newest)
                {
                    continue;
                }

                if (selection-- == 0)
                {
                    return candidate;
                }
            }
        }

        return newest;
    }

    private ComboElement CreateElement(ComboUnlocks type, IReadOnlyList<GameKey> previousKeys) => type switch
    {
        ComboUnlocks.Tap => new Tap(RandomKey()),
        ComboUnlocks.Chord => CreateChord(),
        ComboUnlocks.Hold => new Hold(RandomKeyExcept(previousKeys), HoldDurationSeconds),
        ComboUnlocks.Mash => new Mash(RandomKeyExcept(previousKeys), _random.Next(3, 6)),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private ComboElement CreateTeachingElement(ComboUnlocks kind) => kind switch
    {
        ComboUnlocks.Tap => new Tap(RandomKey()),
        ComboUnlocks.Chord => CreateChord(),
        ComboUnlocks.Hold => new Hold(RandomKey(), HoldDurationSeconds),
        ComboUnlocks.Mash => new Mash(RandomKey(), _random.Next(3, 6)),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), "A teaching combo requires one element type.")
    };

    private Chord CreateChord()
    {
        var first = RandomKey();
        var secondKeys = new List<GameKey>(4);
        foreach (var key in Enum.GetValues<GameKey>())
        {
            if (key != first && !AreOpposing(first, key))
            {
                secondKeys.Add(key);
            }
        }

        return new Chord(new[] { first, secondKeys[_random.Next(secondKeys.Count)] });
    }

    private GameKey FindInactiveKey(IReadOnlySet<GameKey>? activeKeys)
    {
        var inactive = new List<GameKey>(8);
        foreach (var key in Enum.GetValues<GameKey>())
        {
            if (activeKeys is null || !activeKeys.Contains(key))
            {
                inactive.Add(key);
            }
        }

        return inactive.Count > 0 ? inactive[_random.Next(inactive.Count)] : RandomKey();
    }

    private GameKey RandomKeyExcept(IReadOnlyCollection<GameKey> excluded)
    {
        var keys = new List<GameKey>(7);
        foreach (var key in Enum.GetValues<GameKey>())
        {
            var isExcluded = false;
            foreach (var excludedKey in excluded)
            {
                isExcluded |= excludedKey == key;
            }

            if (!isExcluded)
            {
                keys.Add(key);
            }
        }

        return keys[_random.Next(keys.Count)];
    }

    private GameKey RandomKey() => (GameKey)_random.Next(Enum.GetValues<GameKey>().Length);

    /// <summary>True when any phase of <paramref name="combo"/> (as typed) starts with one of <paramref name="keys"/>.</summary>
    private static bool StartsAnyPhaseWith(Combo combo, IReadOnlySet<GameKey> keys)
    {
        foreach (var phase in combo.ExpectedInputs())
        {
            if (keys.Contains(GetFirstKey(phase.Elements[0])))
            {
                return true;
            }
        }

        return false;
    }

    private static GameKey GetFirstKey(ComboElement element) => element switch
    {
        Tap tap => tap.Key,
        Chord chord => chord.Keys[0],
        Hold hold => hold.Key,
        Mash mash => mash.Key,
        _ => throw new NotSupportedException("Unsupported combo element type.")
    };

    private static IReadOnlyList<GameKey> GetKeys(ComboElement element) => element switch
    {
        Tap tap => new[] { tap.Key },
        Chord chord => chord.Keys,
        Hold hold => new[] { hold.Key },
        Mash mash => new[] { mash.Key },
        _ => throw new NotSupportedException("Unsupported combo element type.")
    };

    private static int GetGlyphCount(ComboElement element) => element is Chord chord ? chord.Keys.Count : 1;
    private static int GetGlyphCount(ComboUnlocks type) => type == ComboUnlocks.Chord ? 2 : 1;
    private static int GetCost(ComboUnlocks type) => type switch
    {
        ComboUnlocks.Tap => 1,
        ComboUnlocks.Chord or ComboUnlocks.Hold or ComboUnlocks.Mash => 2,
        _ => int.MaxValue
    };

    private float RandomRange(float min, float max) => min == max ? min : min + (float)_random.NextDouble() * (max - min);

    private float RollBudget(DifficultySettings settings)
    {
        var min = settings.BudgetMin;
        var max = settings.BudgetMax;
        if (min == MathF.Truncate(min) && max == MathF.Truncate(max) && max < int.MaxValue)
        {
            return _random.Next((int)min, (int)max + 1);
        }

        return RandomRange(min, max);
    }

    private static bool AreOpposing(GameKey first, GameKey second) =>
        (first, second) is (GameKey.Up, GameKey.Down) or (GameKey.Down, GameKey.Up) or
            (GameKey.Left, GameKey.Right) or (GameKey.Right, GameKey.Left);
}