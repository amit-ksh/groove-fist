using System;
using RoninRumble.Inputs;

namespace RoninRumble.Gameplay.Core;

public readonly record struct KeyAppearance(float Red, float Green, float Blue, string Symbol);

/// <summary>
/// Each direction's colour and arrow. An enemy wears its lane's colours (GDD 7): a straight lane in one colour, a
/// diagonal in two halves. The ring lights each lane in the same colours.
/// </summary>
public static class KeyPalette
{
    public static KeyAppearance Get(GameKey key) => key switch
    {
        GameKey.Up => new KeyAppearance(0.15f, 0.9f, 1f, "↑"),
        GameKey.Down => new KeyAppearance(1f, 0.82f, 0.1f, "↓"),
        GameKey.Left => new KeyAppearance(1f, 0.2f, 0.62f, "←"),
        GameKey.Right => new KeyAppearance(0.35f, 1f, 0.35f, "→"),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
    };
}
