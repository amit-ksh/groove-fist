using System;
using RoninRumble.Combos;

namespace RoninRumble.Gameplay.Core;

/// <param name="SymbolScale">Font-size factor that evens out glyph sizes: the fallback font draws □ much smaller than ○.</param>
public readonly record struct KeyAppearance(float Red, float Green, float Blue, int ShapeId, string Symbol, float SymbolScale = 1f);

public static class KeyPalette
{
    public static KeyAppearance Get(GameKey key) => key switch
    {
        GameKey.Up => new KeyAppearance(0.15f, 0.9f, 1f, 0, "↑"),
        GameKey.Down => new KeyAppearance(1f, 0.9f, 0.1f, 1, "↓"),
        GameKey.Left => new KeyAppearance(1f, 0.1f, 0.65f, 2, "←"),
        GameKey.Right => new KeyAppearance(0.2f, 0.4f, 1f, 3, "→"),
        GameKey.A => new KeyAppearance(1f, 0f, 0f, 4, "○"),
        GameKey.B => new KeyAppearance(0.1f, 1f, 0.1f, 5, "△"),
        GameKey.C => new KeyAppearance(0.65f, 0.15f, 1f, 6, "□", 1.7f),
        GameKey.D => new KeyAppearance(1f, 0.5f, 0f, 7, "◇", 1.3f),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
    };
}