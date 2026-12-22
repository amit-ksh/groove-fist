using System;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public class GameModeTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public void DailySeedIsStablePerDayAndDiffersAcrossDays()
    {
        Assert.Equal(DailySeed.For(Today), DailySeed.For(new DateOnly(2026, 12, 22)));
        Assert.NotEqual(DailySeed.For(Today), DailySeed.For(Today.AddDays(1)));
        Assert.NotEqual(0, DailySeed.For(Today));
        Assert.Equal("2026-12-22", DailySeed.Key(Today));
    }

    [Fact]
    public void SetupsMatchTheModes()
    {
        var daily = RunSetup.Daily(Today, firstAttemptToday: true);
        Assert.Equal(DailySeed.For(Today), daily.Seed);
        Assert.True(daily.Ranked && daily.Countdown);
        Assert.False(RunSetup.Daily(Today, false).Ranked);
        Assert.True(RunSetup.Endless().Ranked);
        Assert.False(RunSetup.Practice(4).Ranked);
        Assert.Equal(240, RunSetup.Practice(4).StartSeconds);
        Assert.Equal(RunSetup.MaxPracticeMinute * 60, RunSetup.Practice(99).StartSeconds);
        Assert.Equal(0, RunSetup.Practice(-3).StartSeconds);
        Assert.Equal(0, RunSetup.Endless().StartSeconds);
        Assert.True(RunSetup.Practice(2).HoldsClock && RunSetup.Tutorial().HoldsClock && !RunSetup.Endless().HoldsClock);
    }

    [Fact]
    public void RetrySkipsTheCountdownAndNeverRanksASecondDailyAttempt()
    {
        var retry = RunSetup.Daily(Today, true).ForRetry();
        Assert.False(retry.Countdown);
        Assert.False(retry.Ranked);
        Assert.Equal(DailySeed.For(Today), retry.Seed);
        Assert.True(RunSetup.Endless().ForRetry().Ranked);
    }

    [Fact]
    public void AssistAppliesToEndlessAndPracticeButNeverRanks()
    {
        var endless = RunSetup.Endless().WithAssist(true);
        Assert.True(endless.Assisted);
        Assert.False(endless.Ranked);
        Assert.False(endless.ForRetry().Ranked);
        Assert.True(RunSetup.Practice(3).WithAssist(true).Assisted);
        Assert.False(RunSetup.Daily(Today, true).WithAssist(true).Assisted);
        Assert.True(RunSetup.Daily(Today, true).WithAssist(true).Ranked);
        Assert.False(RunSetup.Tutorial().WithAssist(true).Assisted);
        var plain = RunSetup.Endless();
        Assert.Same(plain, plain.WithAssist(false));
    }

    [Fact]
    public void RunClockFormatsMinutesAndSeconds()
    {
        Assert.Equal("0:00", RunClock.Format(0d));
        Assert.Equal("4:07", RunClock.Format(247.9d));
        Assert.Equal("12:00", RunClock.Format(720d));
        Assert.Equal("-", RunClock.Format(0d, zeroAsDash: true));
        Assert.Equal("1:05", RunClock.Format(65d, zeroAsDash: true));
    }

    [Fact]
    public void SaveDataRoundTripsEverySection()
    {
        var data = new SaveData { TutorialDone = true, TargetHintShown = true };
        Assert.True(data.HighScores.TryAdd(Entry("AMIT", 500)));
        data.MarkDailyAttempt(Today);
        Assert.True(data.TrySubmitDaily(Entry("DAY", 300), Today));
        data.RecordRun(12);

        var loaded = SaveData.FromJson(data.ToJson());

        Assert.True(loaded.TutorialDone && loaded.TargetHintShown);
        Assert.Equal(500, loaded.HighScores.Entries[0].Score);
        Assert.Equal(300, loaded.DailyScoresFor(Today)[0].Score);
        Assert.Empty(loaded.DailyScoresFor(Today.AddDays(1)));
        Assert.True(loaded.AttemptedDaily(Today));
        Assert.False(loaded.AttemptedDaily(Today.AddDays(1)));
        Assert.Equal(1, loaded.Runs);
        Assert.Equal(12, loaded.TotalKills);
    }

    [Fact]
    public void ANewDayStartsAFreshDailyBoard()
    {
        var data = new SaveData();
        data.TrySubmitDaily(Entry("OLD", 900), Today);
        data.TrySubmitDaily(Entry("NEW", 100), Today.AddDays(1));
        Assert.Single(data.DailyScoresFor(Today.AddDays(1)));
        Assert.Empty(data.DailyScoresFor(Today));
    }

    [Fact]
    public void Version1SavesWithOnlyHighScoresStillLoad()
    {
        const string legacy = """
            { "version": 1, "highScores": [ { "name": "AMI", "score": 123450, "tier": 9, "bestStreak": 77,
              "achievedAt": "2026-12-20T10:00:00+00:00", "seed": 12345, "assisted": false } ] }
            """;

        var loaded = SaveData.FromJson(legacy);

        Assert.Equal(123450, loaded.HighScores.Entries[0].Score);
        // Old entries recorded waves ("tier"), not time: they load with no survival time, shown as -.
        Assert.Equal(0, loaded.HighScores.Entries[0].SurvivedSeconds);
        Assert.Contains("\"survived\": 0", loaded.ToJson());
        Assert.False(loaded.TutorialDone);
        Assert.Equal(0, loaded.Runs);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{ \"version\": 2, \"highScores\": [] }")]
    [InlineData("{ \"version\": 1, \"highScores\": [ { \"name\": \"X\", \"score\": -5 } ] }")]
    public void DamagedSavesFallBackToDefaults(string json)
    {
        var loaded = SaveData.FromJson(json);
        Assert.Empty(loaded.HighScores.Entries);
        Assert.False(loaded.TutorialDone);
    }

    [Fact]
    public void ADamagedDailyBlockKeepsTheTopTen()
    {
        var data = new SaveData();
        data.HighScores.TryAdd(Entry("KEEP", 700));
        var json = data.ToJson().Replace("\"scores\": []", "\"scores\": [ { \"name\": \"X\" } ]", StringComparison.Ordinal);

        Assert.NotEqual(data.ToJson(), json);

        var loaded = SaveData.FromJson(json);

        Assert.Equal(700, loaded.HighScores.Entries[0].Score);
    }

    private static LeaderboardEntry Entry(string name, long score) =>
        new(name, score, 3, 4, new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero), 7, false);
}
