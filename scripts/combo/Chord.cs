using System;
using System.Collections.Generic;

namespace RoninRumble.Combos;

public sealed record Chord : ComboElement
{
    public Chord(IReadOnlyList<GameKey> keys) : base(2)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (keys.Count < 2)
        {
            throw new ArgumentException("A chord must contain at least two keys.", nameof(keys));
        }

        var copy = new GameKey[keys.Count];
        var keyMask = 0;
        for (var index = 0; index < keys.Count; index++)
        {
            var key = keys[index];
            var bit = GetKeyMask(key);
            if ((keyMask & bit) != 0)
            {
                throw new ArgumentException("A chord cannot contain duplicate keys.", nameof(keys));
            }

            keyMask |= bit;
            copy[index] = key;
        }

        Keys = Array.AsReadOnly(copy);
    }

    public IReadOnlyList<GameKey> Keys { get; }

    private static int GetKeyMask(GameKey key)
    {
        var keyIndex = (int)key;
        if (keyIndex < 0 || keyIndex > (int)GameKey.D)
        {
            throw new ArgumentOutOfRangeException(nameof(key));
        }

        return 1 << keyIndex;
    }
}