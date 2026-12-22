using System;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class ScoreCalculatorTests
{
    [Theory]
    [InlineData(Judgment.Perfect, 0, false, 300)]
    [InlineData(Judgment.Great, 0, false, 200)]
    [InlineData(Judgment.Good, 10, false, 150)]
    [InlineData(Judgment.Perfect, 20, true, 1_200)]
    [InlineData(Judgment.Miss, 5, false, 0)]
    public void HitsScoreValueTimesStreakTimesOverdrive(Judgment judgment, int streak, bool overdrive, long expected)
    {
        Assert.Equal(expected, ScoreCalculator.HitScore(judgment, streak, overdrive));
    }

    [Fact]
    public void TheStreakMultiplierCapsAtFour()
    {
        Assert.Equal(4d, ScoreCalculator.StreakMultiplier(500), 6);
        Assert.Equal(1.5d, ScoreCalculator.StreakMultiplier(10), 6);
        Assert.Throws<ArgumentOutOfRangeException>(() => ScoreCalculator.StreakMultiplier(-1));
    }
}
