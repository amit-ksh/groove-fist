using System;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class RunStateTests
{
    [Fact]
    public void HitsScoreAndExtendTheStreak()
    {
        var state = new RunState();
        state.RecordHit(Judgment.Perfect, 300);
        state.RecordHit(Judgment.Good, 105);
        Assert.Equal(405, state.Score);
        Assert.Equal(2, state.Streak);
        Assert.Equal(2, state.BestStreak);
        Assert.Equal((1, 0, 1), (state.Perfects, state.Greats, state.Goods));
        Assert.Equal(0, state.Kills);
        state.RecordKill();
        Assert.Equal(1, state.Kills);
    }

    [Fact]
    public void AMissResetsTheStreakAndCountsAgainstAccuracy()
    {
        var state = new RunState();
        var mistakes = 0;
        state.MistakeMade += () => mistakes++;
        state.RecordHit(Judgment.Great, 200);
        state.RecordHit(Judgment.Great, 210);
        state.RecordMiss();
        Assert.Equal(0, state.Streak);
        Assert.Equal(2, state.BestStreak);
        Assert.Equal(1, mistakes);
        Assert.Equal(200d / 3d, state.AccuracyPercent, 6);
    }

    [Fact]
    public void AMissIsNotAHit()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RunState().RecordHit(Judgment.Miss, 0));
    }

    [Fact]
    public void LifeLossResetsTheStreakAndEndsTheRunAtZeroLives()
    {
        var state = new RunState();
        state.RecordHit(Judgment.Perfect, 300);
        state.LoseLife();
        Assert.Equal(0, state.Streak);
        state.LoseLife();
        state.LoseLife();
        Assert.True(state.IsGameOver);
        state.LoseLife();
        Assert.Equal(0, state.Lives);
    }

    [Fact]
    public void ScoreThresholdsAwardLivesUpToTheMaximum()
    {
        var state = new RunState();
        state.AddPoints(RunState.ExtraLifeScoreInterval);
        Assert.Equal(4, state.Lives);
        state.AddPoints(RunState.ExtraLifeScoreInterval * 3);
        Assert.Equal(RunState.MaximumLives, state.Lives);
    }

    [Fact]
    public void WaveAdvanceAwardsTheClearAndNoHitBonuses()
    {
        var state = new RunState();
        state.AdvanceWave();
        Assert.Equal(3_000, state.Score);
        state.LoseLife();
        state.AdvanceWave();
        Assert.Equal(6_000, state.Score);
        Assert.Equal(3, state.WaveReached);
    }

    [Fact]
    public void StrikingADecoyIsAMissWithoutPoints()
    {
        var state = new RunState();
        var mistakes = 0;
        state.MistakeMade += () => mistakes++;
        state.RecordHit(Judgment.Perfect, 300);
        state.RecordDecoyStruck();
        Assert.Equal(300, state.Score);
        Assert.Equal(0, state.Streak);
        Assert.Equal(1, mistakes);
        Assert.Equal(2, state.InputAttempts);
    }

    [Fact]
    public void LettingADecoyPassPaysWithoutTouchingTheStreak()
    {
        var state = new RunState();
        state.RecordHit(Judgment.Good, 100);
        state.RecordDecoyPassed();
        Assert.Equal(100 + RunState.DecoyPassBonus, state.Score);
        Assert.Equal(1, state.Streak);
    }

    [Fact]
    public void StreakMilestonesFireAtTheirExactCounts()
    {
        var state = new RunState();
        var reached = new System.Collections.Generic.List<int>();
        state.MilestoneReached += reached.Add;
        for (var hit = 0; hit < 26; hit++)
        {
            state.RecordHit(Judgment.Good, 0);
        }

        Assert.Equal(new[] { 10, 25 }, reached);
    }

    [Fact]
    public void AccuracyIsFullBeforeAnyStrike()
    {
        Assert.Equal(100d, new RunState().AccuracyPercent);
    }

    [Fact]
    public void NothingChangesAfterGameOver()
    {
        var state = new RunState();
        state.LoseLife();
        state.LoseLife();
        state.LoseLife();
        state.RecordHit(Judgment.Perfect, 1_000);
        state.RecordMiss();
        state.RecordKill();
        state.AdvanceWave();
        Assert.Equal(0, state.Score);
        Assert.Equal(0, state.InputAttempts);
        Assert.Equal(1, state.WaveReached);
    }
}
