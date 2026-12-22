using System;
using System.Collections.Generic;
using RoninRumble.Combos;

namespace RoninRumble.Gameplay.Core;

public sealed class WaveTable
{
    private readonly WaveSettings[] _waves;

    public WaveTable(IReadOnlyList<WaveSettings> waves)
    {
        ArgumentNullException.ThrowIfNull(waves);
        if (waves.Count == 0)
        {
            throw new ArgumentException("At least one wave must be configured.", nameof(waves));
        }

        _waves = new WaveSettings[waves.Count];
        for (var index = 0; index < waves.Count; index++)
        {
            if (waves[index].Wave != index + 1)
            {
                throw new ArgumentException("Configured waves must be sequential and start at wave 1.", nameof(waves));
            }

            _waves[index] = waves[index];
        }
    }

    public WaveSettings Get(int wave)
    {
        if (wave < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(wave));
        }

        if (wave <= _waves.Length)
        {
            return _waves[wave - 1];
        }

        var last = _waves[^1];
        var stepsPastLast = wave - last.Wave;
        return new WaveSettings(
            wave,
            last.BudgetMin + 0.75f * stepsPastLast,
            last.BudgetMax + 0.75f * stepsPastLast,
            Math.Min(8, last.MaxOnScreen + stepsPastLast / 2),
            Math.Max(0.6f, last.SpawnInterval - 0.08f * stepsPastLast),
            Math.Max(2.2f, last.ApproachTime - 0.35f * stepsPastLast),
            last.Unlocks,
            Math.Min(0.4f, last.ModifierChance + 0.05f * stepsPastLast));
    }
}