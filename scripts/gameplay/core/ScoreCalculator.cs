using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>GDD 9.1: a hit scores its judgement value × the streak multiplier × the Overdrive multiplier.</summary>
public static class ScoreCalculator
{
    public const double StreakStep = 0.05;
    public const double MaximumStreakMultiplier = 4d;

    public static double StreakMultiplier(int streak)
    {
        if (streak < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(streak));
        }

        return Math.Min(1d + StreakStep * streak, MaximumStreakMultiplier);
    }

    /// <param name="streak">Hits in a row before this one, so the first hit of a streak scores ×1.0.</param>
    public static long HitScore(Judgment judgment, int streak, bool isOverdrive = false)
    {
        var score = Judge.Value(judgment) * StreakMultiplier(streak) * (isOverdrive ? 2d : 1d);
        return checked((long)Math.Round(score, MidpointRounding.AwayFromZero));
    }
}
