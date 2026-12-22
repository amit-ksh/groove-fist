using System;
using System.Collections.Generic;
using RoninRumble.Inputs;

namespace RoninRumble.Gameplay.Core;

/// <summary>
/// The eight directions an enemy can come from (GDD 5). Lane 0 is north (screen up, world -Z), numbered clockwise as
/// seen from the camera. A straight lane is one key; a diagonal is its two neighbours pressed together.
/// </summary>
public static class Lanes
{
    public const int Count = 8;

    private static readonly GameKey[][] KeysByLane =
    {
        new[] { GameKey.Up },
        new[] { GameKey.Up, GameKey.Right },
        new[] { GameKey.Right },
        new[] { GameKey.Down, GameKey.Right },
        new[] { GameKey.Down },
        new[] { GameKey.Down, GameKey.Left },
        new[] { GameKey.Left },
        new[] { GameKey.Up, GameKey.Left }
    };

    public static IReadOnlyList<GameKey> Keys(int lane) => KeysByLane[Wrap(lane)];

    public static bool IsDiagonal(int lane) => Wrap(lane) % 2 == 1;

    /// <summary>The lane a set of pressed keys strikes, or null for no keys, three or more, or opposite keys.</summary>
    public static int? FromKeys(IReadOnlyList<GameKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var up = false;
        var down = false;
        var left = false;
        var right = false;
        foreach (var key in keys)
        {
            switch (key)
            {
                case GameKey.Up: up = true; break;
                case GameKey.Down: down = true; break;
                case GameKey.Left: left = true; break;
                case GameKey.Right: right = true; break;
            }
        }

        if (up && down || left && right)
        {
            return null;
        }

        return (up, down, left, right) switch
        {
            (true, _, false, false) => 0,
            (true, _, false, true) => 1,
            (false, false, false, true) => 2,
            (_, true, false, true) => 3,
            (false, true, false, false) => 4,
            (_, true, true, false) => 5,
            (false, false, true, false) => 6,
            (true, _, true, false) => 7,
            _ => null
        };
    }

    /// <summary>Unit direction from the hero towards the lane on the floor plane: (x, z) with north = -z.</summary>
    public static (float X, float Z) Direction(int lane)
    {
        var angle = Wrap(lane) * MathF.PI / 4f;
        return (MathF.Sin(angle), -MathF.Cos(angle));
    }

    /// <summary>Steps round the circle, wrapping: Offset(7, 1) is 0.</summary>
    public static int Offset(int lane, int steps) => Wrap(lane + steps);

    public static int Wrap(int lane) => ((lane % Count) + Count) % Count;
}
