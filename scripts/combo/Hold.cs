using System;

namespace RoninRumble.Combos;

public sealed record Hold : ComboElement
{
    public Hold(GameKey key, float seconds) : base(2)
    {
        if (!float.IsFinite(seconds) || seconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), "Hold duration must be positive and finite.");
        }

        Key = key;
        Seconds = seconds;
    }

    public GameKey Key { get; }
    public float Seconds { get; }
}