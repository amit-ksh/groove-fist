using System;

namespace RoninRumble.Gameplay.Core;

public static class ScoreCalculator
{
    public const int BaseValue = 100;
    public const int MaximumStreakMultiplier = 5;

    public static long CalculateKillScore(
        int glyphCount,
        int cleanKills,
        double elapsedSeconds,
        double approachTimeSeconds,
        bool isOverdrive = false)
    {
        if (glyphCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(glyphCount));
        }

        if (cleanKills < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cleanKills));
        }

        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        }

        if (!double.IsFinite(approachTimeSeconds) || approachTimeSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(approachTimeSeconds));
        }

        var streakMultiplier = Math.Min(1d + 0.1d * cleanKills, MaximumStreakMultiplier);
        var speedBonus = elapsedSeconds <= approachTimeSeconds * 0.4d
            ? 1.5d
            : elapsedSeconds <= approachTimeSeconds * 0.7d
                ? 1.25d
                : 1d;
        var overdriveMultiplier = isOverdrive ? 2d : 1d;
        var score = BaseValue * (double)glyphCount * streakMultiplier * speedBonus * overdriveMultiplier;
        return checked((long)Math.Round(score, MidpointRounding.AwayFromZero));
    }
}