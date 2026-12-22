using System;
using System.Globalization;

namespace RoninRumble.Gameplay.Core;

/// <summary>GDD section 10: everyone gets the same seed for the same UTC day.</summary>
public static class DailySeed
{
    public static long For(DateOnly utcDate)
    {
        // FNV-1a over a stable date string: identical on every platform and runtime, never zero.
        var text = "RONIN-RUMBLE-" + utcDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var hash = 14695981039346656037UL;
        foreach (var character in text)
        {
            hash = (hash ^ character) * 1099511628211UL;
        }

        var seed = unchecked((long)hash);
        return seed == 0 ? 1 : seed;
    }

    public static string Key(DateOnly utcDate) => utcDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
