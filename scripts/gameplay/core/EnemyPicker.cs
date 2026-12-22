using System;
using System.Collections.Generic;

namespace RoninRumble.Gameplay.Core;

public static class EnemyPicker
{
    /// <summary>Weighted choice: maps a uniform sample in [0, 1) onto the cumulative weights.</summary>
    public static int Pick(IReadOnlyList<float> weights, double unit)
    {
        ArgumentNullException.ThrowIfNull(weights);
        var total = 0d;
        for (var index = 0; index < weights.Count; index++)
        {
            if (!float.IsFinite(weights[index]) || weights[index] < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(weights), "Weights must be finite and non-negative.");
            }

            total += weights[index];
        }

        if (total <= 0d)
        {
            throw new ArgumentException("At least one weight must be positive.", nameof(weights));
        }

        var target = Math.Clamp(unit, 0d, 1d) * total;
        var cumulative = 0d;
        var last = 0;
        for (var index = 0; index < weights.Count; index++)
        {
            if (weights[index] <= 0f)
            {
                continue;
            }

            last = index;
            cumulative += weights[index];
            if (target < cumulative)
            {
                return index;
            }
        }

        return last;
    }
}
