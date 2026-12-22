using System;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class ScoreCalculatorTests
{
    [Fact]
    public void CalculateKillScoreAppliesGlyphStreakSpeedAndOverdriveMultipliers()
    {
        var score = ScoreCalculator.CalculateKillScore(2, 3, 2, 6, true);

        Assert.Equal(780, score);
    }

    [Theory]
    [InlineData(4, 10, 150)]
    [InlineData(7, 10, 125)]
    [InlineData(7.001, 10, 100)]
    public void CalculateKillScoreUsesTheExpectedSpeedBonusBoundaries(double elapsed, double approachTime, long expected)
    {
        Assert.Equal(expected, ScoreCalculator.CalculateKillScore(1, 0, elapsed, approachTime));
    }

    [Fact]
    public void CalculateKillScoreCapsTheStreakMultiplierAndRoundsHalfPointsUp()
    {
        Assert.Equal(500, ScoreCalculator.CalculateKillScore(1, 100, 8, 10));
        Assert.Equal(138, ScoreCalculator.CalculateKillScore(1, 1, 7, 10));
    }

    [Theory]
    [InlineData(0, 0, 0, 1)]
    [InlineData(-1, 0, 0, 1)]
    [InlineData(1, -1, 0, 1)]
    [InlineData(1, 0, -1, 1)]
    [InlineData(1, 0, 0, 0)]
    public void CalculateKillScoreRejectsInvalidInputs(int glyphCount, int cleanKills, double elapsed, double approachTime)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ScoreCalculator.CalculateKillScore(glyphCount, cleanKills, elapsed, approachTime));
    }
}