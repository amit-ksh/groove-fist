using System.Collections.Generic;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class RunStateTests
{
    [Fact]
    public void RecordKillAddsPointsAndAdvancesTheCurrentAndBestStreaks()
    {
        var state = new RunState();

        state.RecordKill(150);
        state.RecordKill(225);

        Assert.Equal(375, state.Score);
        Assert.Equal(2, state.CleanKills);
        Assert.Equal(2, state.BestStreak);
        Assert.Equal(2, state.Kills);
    }

    [Fact]
    public void WrongInputResetsTheStreakAndContributesToAccuracy()
    {
        var state = new RunState();
        state.RecordKill(100);
        state.RecordInput(true);
        state.RecordInput(true);

        state.RecordInput(false);

        Assert.Equal(0, state.CleanKills);
        Assert.Equal(3, state.InputAttempts);
        Assert.Equal(2, state.CorrectInputs);
        Assert.Equal(200d / 3d, state.AccuracyPercent, 5);
    }

    [Fact]
    public void LifeLossResetsStreakAndEndsTheRunAtZeroLives()
    {
        var state = new RunState();
        state.RecordKill(100);
        state.LoseLife();
        state.LoseLife();

        Assert.Equal(1, state.Lives);
        Assert.Equal(0, state.CleanKills);
        Assert.False(state.IsGameOver);

        state.LoseLife();

        Assert.Equal(0, state.Lives);
        Assert.True(state.IsGameOver);
    }

    [Fact]
    public void ScoreThresholdsAwardLivesAndRespectTheMaximum()
    {
        var state = new RunState();
        state.AddPoints(150_000);

        Assert.Equal(5, state.Lives);

        state.LoseLife();
        state.AddPoints(50_000);

        Assert.Equal(5, state.Lives);
    }

    [Fact]
    public void WaveAdvanceAwardsClearAndNoHitBonusesAndResetsWaveDamage()
    {
        var state = new RunState();

        state.AdvanceWave();
        Assert.Equal(2, state.WaveReached);
        Assert.Equal(3_000, state.Score);

        state.LoseLife();
        state.AdvanceWave();

        Assert.Equal(3, state.WaveReached);
        Assert.Equal(6_000, state.Score);
    }

    [Fact]
    public void StrikingADecoyResetsTheStreakWithoutScoring()
    {
        var state = new RunState();
        state.RecordKill(100);
        state.RecordKill(100);

        state.RecordDecoyStruck();

        Assert.Equal(200, state.Score);
        Assert.Equal(0, state.CleanKills);
        Assert.Equal(2, state.BestStreak);
        Assert.Equal(2, state.Kills);
    }

    [Fact]
    public void DecoyPassAwardsBonusWithoutAdvancingTheKillStreak()
    {
        var state = new RunState();
        state.RecordKill(100);

        state.RecordDecoyPassed();

        Assert.Equal(350, state.Score);
        Assert.Equal(1, state.CleanKills);
        Assert.Equal(1, state.Kills);
    }

    [Fact]
    public void CleanKillMilestonesAreRaisedAtTheirExactStreaks()
    {
        var state = new RunState();
        var milestones = new List<int>();
        state.MilestoneReached += milestones.Add;

        for (var index = 0; index < 25; index++)
        {
            state.RecordKill(0);
        }

        Assert.Equal(new[] { 10, 25 }, milestones);
    }

    [Fact]
    public void AccuracyIsPerfectUntilAnInputAttemptIsRecorded()
    {
        var state = new RunState();

        Assert.Equal(100d, state.AccuracyPercent);

        state.RecordInput(false);

        Assert.Equal(0d, state.AccuracyPercent);
    }

    [Fact]
    public void RunStateCannotChangeAfterGameOver()
    {
        var state = new RunState();
        state.AddPoints(49_000);
        state.LoseLife();
        state.LoseLife();
        state.LoseLife();

        state.AddPoints(1_000);
        state.RecordKill(1_000);
        state.RecordInput(true);
        state.AdvanceWave();

        Assert.True(state.IsGameOver);
        Assert.Equal(0, state.Lives);
        Assert.Equal(49_000, state.Score);
        Assert.Equal(0, state.Kills);
        Assert.Equal(1, state.WaveReached);
        Assert.Equal(0, state.InputAttempts);
    }
}