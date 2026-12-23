using System;
using GrooveFist.Gameplay.Core;
using Xunit;

namespace GrooveFist.Tests;

public class GameModeTests
{
    [Fact]
    public void SetupsMatchTheModes()
    {
        Assert.True(RunSetup.Endless().Ranked && RunSetup.Endless().Countdown);
        Assert.False(RunSetup.Tutorial().Ranked);
        Assert.True(RunSetup.Tutorial().HoldsClock && !RunSetup.Endless().HoldsClock);
    }

    [Fact]
    public void RetrySkipsTheCountdownAndStaysRanked()
    {
        var retry = RunSetup.Endless().ForRetry();
        Assert.False(retry.Countdown);
        Assert.True(retry.Ranked);
    }

    [Fact]
    public void AssistAppliesToEndlessButNeverRanks()
    {
        var endless = RunSetup.Endless().WithAssist(true);
        Assert.True(endless.Assisted);
        Assert.False(endless.Ranked);
        Assert.False(endless.ForRetry().Ranked);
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
        data.RecordRun(12);

        var loaded = SaveData.FromJson(data.ToJson());

        Assert.True(loaded.TutorialDone && loaded.TargetHintShown);
        Assert.Equal(500, loaded.HighScores.Entries[0].Score);
        Assert.Equal(1, loaded.Runs);
        Assert.Equal(12, loaded.TotalKills);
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
    public void SavesFromBeforeDailyRemovalKeepTheTopTenAndDropTheDailyBlock()
    {
        const string old = """
            { "version": 1, "highScores": [ { "name": "KEEP", "score": 700, "survived": 3, "bestStreak": 4,
              "achievedAt": "2026-12-20T10:00:00+00:00", "seed": 7, "assisted": false } ],
              "daily": { "date": "2026-12-20", "scores": [] }, "lastDailyAttempt": "2026-12-20" }
            """;

        var loaded = SaveData.FromJson(old);

        Assert.Equal(700, loaded.HighScores.Entries[0].Score);
        Assert.DoesNotContain("daily", loaded.ToJson(), StringComparison.OrdinalIgnoreCase);
    }

    private static LeaderboardEntry Entry(string name, long score) =>
        new(name, score, 3, 4, new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero), 7, false);
}
