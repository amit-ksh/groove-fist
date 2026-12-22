using System;
using System.Collections.Generic;

namespace RoninRumble.Combos;

public sealed record Combo
{
    public Combo(IReadOnlyList<ComboPhase> phases, ComboModifier modifier, bool isDecoy)
    {
        ArgumentNullException.ThrowIfNull(phases);
        if (phases.Count == 0)
        {
            throw new ArgumentException("A combo must contain at least one phase.", nameof(phases));
        }

        if ((modifier & ~(ComboModifier.Reverse | ComboModifier.Mirror)) != ComboModifier.None)
        {
            throw new ArgumentOutOfRangeException(nameof(modifier));
        }

        var copy = new ComboPhase[phases.Count];
        for (var index = 0; index < phases.Count; index++)
        {
            copy[index] = phases[index] ?? throw new ArgumentException("A combo cannot contain null phases.", nameof(phases));
        }

        Phases = Array.AsReadOnly(copy);
        Modifier = modifier;
        IsDecoy = isDecoy;
    }

    public IReadOnlyList<ComboPhase> Phases { get; }
    public ComboModifier Modifier { get; }
    public bool IsDecoy { get; }

    public IReadOnlyList<ComboPhase> ExpectedInputs()
    {
        var reverse = (Modifier & ComboModifier.Reverse) != 0;
        var mirror = (Modifier & ComboModifier.Mirror) != 0;
        if (!reverse && !mirror)
        {
            return Phases;
        }

        var expectedPhases = new ComboPhase[Phases.Count];
        for (var phaseIndex = 0; phaseIndex < Phases.Count; phaseIndex++)
        {
            var sourceElements = Phases[phaseIndex].Elements;
            var expectedElements = new ComboElement[sourceElements.Count];
            for (var elementIndex = 0; elementIndex < sourceElements.Count; elementIndex++)
            {
                var sourceIndex = reverse ? sourceElements.Count - 1 - elementIndex : elementIndex;
                var element = sourceElements[sourceIndex];
                expectedElements[elementIndex] = mirror ? MirrorElement(element) : element;
            }

            expectedPhases[phaseIndex] = new ComboPhase(expectedElements);
        }

        return Array.AsReadOnly(expectedPhases);
    }

    public bool HasChord
    {
        get
        {
            for (var phaseIndex = 0; phaseIndex < Phases.Count; phaseIndex++)
            {
                var elements = Phases[phaseIndex].Elements;
                for (var elementIndex = 0; elementIndex < elements.Count; elementIndex++)
                {
                    if (elements[elementIndex] is Chord)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    public int GlyphCount
    {
        get
        {
            var count = 0;
            for (var phaseIndex = 0; phaseIndex < Phases.Count; phaseIndex++)
            {
                var elements = Phases[phaseIndex].Elements;
                for (var elementIndex = 0; elementIndex < elements.Count; elementIndex++)
                {
                    count = checked(count + GetGlyphCount(elements[elementIndex]));
                }
            }

            return count;
        }
    }

    private static ComboElement MirrorElement(ComboElement element) => element switch
    {
        Tap tap => new Tap(MirrorKey(tap.Key)),
        Chord chord => MirrorChord(chord),
        Hold hold => new Hold(MirrorKey(hold.Key), hold.Seconds),
        Mash mash => new Mash(MirrorKey(mash.Key), mash.Count),
        _ => throw new NotSupportedException($"Unsupported combo element type: {element.GetType().Name}.")
    };

    private static Chord MirrorChord(Chord chord)
    {
        var keys = new GameKey[chord.Keys.Count];
        for (var index = 0; index < chord.Keys.Count; index++)
        {
            keys[index] = MirrorKey(chord.Keys[index]);
        }

        return new Chord(keys);
    }

    private static GameKey MirrorKey(GameKey key) => key switch
    {
        GameKey.Left => GameKey.Right,
        GameKey.Right => GameKey.Left,
        GameKey.A => GameKey.D,
        GameKey.D => GameKey.A,
        GameKey.B => GameKey.C,
        GameKey.C => GameKey.B,
        _ => key
    };

    private static int GetGlyphCount(ComboElement element) => element switch
    {
        Tap => 1,
        Chord chord => chord.Keys.Count,
        Hold => 1,
        Mash => 1,
        _ => throw new NotSupportedException($"Unsupported combo element type: {element.GetType().Name}.")
    };
}