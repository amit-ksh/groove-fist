using System;
using System.Collections.Generic;

namespace RoninRumble.Combos;

public sealed record ComboPhase
{
    public ComboPhase(IReadOnlyList<ComboElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        if (elements.Count == 0)
        {
            throw new ArgumentException("A combo phase must contain at least one element.", nameof(elements));
        }

        var copy = new ComboElement[elements.Count];
        for (var index = 0; index < elements.Count; index++)
        {
            copy[index] = elements[index] ?? throw new ArgumentException("A combo phase cannot contain null elements.", nameof(elements));
        }

        Elements = Array.AsReadOnly(copy);
    }

    public IReadOnlyList<ComboElement> Elements { get; }
}