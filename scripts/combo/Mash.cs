using System;

namespace RoninRumble.Combos;

public sealed record Mash : ComboElement
{
    public Mash(GameKey key, int count) : base(2)
    {
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Mash count must be at least one.");
        }

        Key = key;
        Count = count;
    }

    public GameKey Key { get; }
    public int Count { get; }
}