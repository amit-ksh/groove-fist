using System;
using System.Collections.Generic;
using System.Linq;

namespace GrooveFist.Gameplay.Core;

/// <summary>
/// The players known on this PC, arcade style: just names, no passwords. Saving a score under a name adds it; a name
/// already here is the same player, so the Game Over screen confirms before adding a score to it. Names compare
/// case-insensitively ("Amit" = "AMIT") and keep the casing they were first saved with.
/// </summary>
public sealed class PlayerRoster
{
    private readonly Dictionary<string, string> _names = new(StringComparer.OrdinalIgnoreCase);

    public PlayerRoster(IEnumerable<string?>? names = null)
    {
        foreach (var name in names ?? Array.Empty<string?>())
        {
            Add(name);
        }
    }

    public IReadOnlyCollection<string> All => _names.Values.ToArray();

    /// <summary>The trimmed name if it is 3 to 10 characters (the leaderboard's rule), otherwise null.</summary>
    public static string? NormalizeName(string? name) => name?.Trim() is { Length: >= 3 and <= 10 } trimmed ? trimmed : null;

    /// <summary>The saved display name for <paramref name="name"/> (its original casing), or null if it is new.</summary>
    public string? Find(string? name) => NormalizeName(name) is { } key && _names.TryGetValue(key, out var saved) ? saved : null;

    /// <summary>Adds a valid name if it is new; returns the display name it is saved under, or null if invalid.</summary>
    public string? Add(string? name)
    {
        if (NormalizeName(name) is not { } key)
        {
            return null;
        }

        _names.TryAdd(key, key);
        return _names[key];
    }
}
