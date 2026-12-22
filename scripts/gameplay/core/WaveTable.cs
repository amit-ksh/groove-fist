using System;
using System.Collections.Generic;

namespace RoninRumble.Gameplay.Core;

/// <summary>The configured waves, extrapolated past the last one per GDD 8.1 (row 7+).</summary>
public sealed class WaveTable
{
    public const double MinApproachBeats = 3d;
    public const double MaxNotesPerBar = 6d;
    public const double MaxOffbeatChance = 0.5d;
    public const double MaxDoubleChance = 0.35d;
    public const int MaxOnScreen = 8;

    private readonly RhythmWave[] _waves;

    public WaveTable(IReadOnlyList<RhythmWave> waves)
    {
        ArgumentNullException.ThrowIfNull(waves);
        if (waves.Count == 0)
        {
            throw new ArgumentException("At least one wave must be configured.", nameof(waves));
        }

        _waves = new RhythmWave[waves.Count];
        for (var index = 0; index < waves.Count; index++)
        {
            if (waves[index].Wave != index + 1)
            {
                throw new ArgumentException("Configured waves must be sequential and start at wave 1.", nameof(waves));
            }

            _waves[index] = waves[index];
        }
    }

    public RhythmWave Get(int wave)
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
        var steps = wave - last.Wave;
        return last with
        {
            Wave = wave,
            ApproachBeats = Math.Max(MinApproachBeats, last.ApproachBeats - 0.25d * steps),
            NotesPerBar = Math.Min(MaxNotesPerBar, last.NotesPerBar + 0.25d * steps),
            OffbeatChance = Math.Min(MaxOffbeatChance, last.OffbeatChance + 0.05d * steps),
            DoubleChance = Math.Min(MaxDoubleChance, last.DoubleChance + 0.05d * steps),
            MaxOnScreen = Math.Min(MaxOnScreen, last.MaxOnScreen + steps / 2)
        };
    }
}
