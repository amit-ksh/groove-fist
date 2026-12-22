using System;
using System.Collections.Generic;

namespace RoninRumble.Core;

public static class KeyBindingRules
{
    /// <summary>
    /// Binds <paramref name="action"/> to <paramref name="code"/>. An action already on that key swaps to the
    /// old key, so no two actions share one. Returns only the bindings that differ from the defaults.
    /// </summary>
    public static Dictionary<string, long> Assign(
        IReadOnlyDictionary<string, long> overrides,
        IReadOnlyDictionary<string, long> defaults,
        string action,
        long code)
    {
        ArgumentNullException.ThrowIfNull(overrides);
        ArgumentNullException.ThrowIfNull(defaults);
        if (!defaults.ContainsKey(action))
        {
            throw new ArgumentException($"Unknown action '{action}'.", nameof(action));
        }

        var effective = new Dictionary<string, long>();
        foreach (var (name, key) in defaults)
        {
            effective[name] = overrides.TryGetValue(name, out var custom) ? custom : key;
        }

        var previous = effective[action];
        foreach (var (name, key) in new Dictionary<string, long>(effective))
        {
            if (name != action && key == code)
            {
                effective[name] = previous;
            }
        }

        effective[action] = code;
        var result = new Dictionary<string, long>();
        foreach (var (name, key) in effective)
        {
            if (defaults[name] != key)
            {
                result[name] = key;
            }
        }

        return result;
    }
}
