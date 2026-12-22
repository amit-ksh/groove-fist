using System;

namespace RoninRumble.Combos;

[Flags]
public enum ComboUnlocks
{
    None = 0,
    Tap = 1 << 0,
    Chord = 1 << 1,
    Hold = 1 << 2,
    Mash = 1 << 3,
    Reverse = 1 << 4,
    Mirror = 1 << 5,
    Decoy = 1 << 6
}

public static class ComboUnlockParser
{
    public static ComboUnlocks Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var result = ComboUnlocks.None;
        var names = value.Split(new[] { ',', '|', ';' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (names.Length == 0)
        {
            throw new ArgumentException("At least one combo unlock is required.", nameof(value));
        }

        foreach (var name in names)
        {
            var unlock = name.ToLowerInvariant() switch
            {
                "tap" => ComboUnlocks.Tap,
                "chord" => ComboUnlocks.Chord,
                "hold" => ComboUnlocks.Hold,
                "mash" => ComboUnlocks.Mash,
                "reverse" => ComboUnlocks.Reverse,
                "mirror" => ComboUnlocks.Mirror,
                "decoy" => ComboUnlocks.Decoy,
                _ => throw new ArgumentException($"Unknown combo unlock '{name}'.", nameof(value))
            };

            if ((result & unlock) != 0)
            {
                throw new ArgumentException($"Duplicate combo unlock '{name}'.", nameof(value));
            }

            result |= unlock;
        }

        return result;
    }
}