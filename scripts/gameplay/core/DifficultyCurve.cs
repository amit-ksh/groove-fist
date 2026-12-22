using System;
using System.Collections.Generic;
using RoninRumble.Combos;

namespace RoninRumble.Gameplay.Core;

/// <summary>One point on the difficulty curve: the settings from <see cref="AtSeconds"/> into the run.</summary>
public sealed record DifficultyStage(double AtSeconds, DifficultySettings Settings, IReadOnlyList<string> EnemyTypes);

/// <summary>
/// GDD 7: difficulty rises smoothly with run time, with no waves. Budgets, respawn delay, approach time and modifier
/// chance are interpolated between stages; population, combo kinds and enemy types step up as each stage is reached.
/// The last stage is the ceiling, set at the edge of human typing speed: past it nothing gets harder.
/// </summary>
public sealed class DifficultyCurve
{
    private readonly DifficultyStage[] _stages;

    public DifficultyCurve(IReadOnlyList<DifficultyStage> stages)
    {
        ArgumentNullException.ThrowIfNull(stages);
        if (stages.Count == 0 || stages[0].AtSeconds != 0d)
        {
            throw new ArgumentException("The curve needs at least one stage, starting at 0 s.", nameof(stages));
        }

        for (var index = 1; index < stages.Count; index++)
        {
            if (!(stages[index].AtSeconds > stages[index - 1].AtSeconds) || !double.IsFinite(stages[index].AtSeconds))
            {
                throw new ArgumentException("Stage times must be finite and strictly increasing.", nameof(stages));
            }
        }

        _stages = new DifficultyStage[stages.Count];
        for (var index = 0; index < stages.Count; index++)
        {
            _stages[index] = stages[index];
        }
    }

    public IReadOnlyList<DifficultyStage> Stages => _stages;

    /// <summary>When the ceiling is reached.</summary>
    public double CeilingSeconds => _stages[^1].AtSeconds;

    /// <summary>0 at the start, 1 at the ceiling and beyond.</summary>
    public double Intensity(double seconds) =>
        CeilingSeconds <= 0d ? 1d : Math.Clamp(seconds / CeilingSeconds, 0d, 1d);

    /// <summary>The index of the last stage reached at <paramref name="seconds"/>.</summary>
    public int StageAt(double seconds)
    {
        var index = 0;
        while (index + 1 < _stages.Length && seconds >= _stages[index + 1].AtSeconds)
        {
            index++;
        }

        return index;
    }

    public DifficultySettings Sample(double seconds)
    {
        var index = StageAt(seconds);
        var start = _stages[index].Settings;
        if (index + 1 == _stages.Length)
        {
            return start;
        }

        var end = _stages[index + 1].Settings;
        var t = (float)((seconds - _stages[index].AtSeconds) / (_stages[index + 1].AtSeconds - _stages[index].AtSeconds));
        t = Math.Clamp(t, 0f, 1f);
        return start with
        {
            BudgetMin = Lerp(start.BudgetMin, end.BudgetMin, t),
            BudgetMax = Lerp(start.BudgetMax, end.BudgetMax, t),
            RespawnDelay = Lerp(start.RespawnDelay, end.RespawnDelay, t),
            ApproachTime = Lerp(start.ApproachTime, end.ApproachTime, t),
            ModifierChance = Lerp(start.ModifierChance, end.ModifierChance, t)
        };
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
}
