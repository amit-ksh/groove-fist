using System;
using System.Linq;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class LeaderboardTests
{
    [Fact]
    public void EntriesAreOrderedByScoreAndCappedAtTen()
    {
        var leaderboard = new Leaderboard();

        for (var score = 1; score <= 11; score++)
        {
            Assert.True(leaderboard.TryAdd(Entry($"R{score:00}", score * 100)));
        }

        Assert.Equal(10, leaderboard.Entries.Count);
        Assert.Equal(1_100, leaderboard.Entries[0].Score);
        Assert.Equal(200, leaderboard.Entries[^1].Score);
        Assert.True(leaderboard.Entries.Zip(leaderboard.Entries.Skip(1), (left, right) => left.Score >= right.Score).All(isOrdered => isOrdered));
    }

    [Fact]
    public void AFullLeaderboardRejectsLowerScoresAndAssistedRuns()
    {
        var leaderboard = new Leaderboard(Enumerable.Range(1, 10).Select(score => Entry($"R{score:00}", score * 100)));

        Assert.False(leaderboard.TryAdd(Entry("LOW", 99)));
        Assert.False(leaderboard.TryAdd(Entry("HELP", 5_000, assisted: true)));
        Assert.Equal(10, leaderboard.Entries.Count);
    }

    [Fact]
    public void AScoreTiedWithTheCutoffCanEnterTheTopTen()
    {
        var leaderboard = new Leaderboard(Enumerable.Range(1, 10).Select(score => Entry($"R{score:00}", score * 100)));

        Assert.True(leaderboard.TryAdd(Entry("TIE", 100)));

        Assert.Equal(10, leaderboard.Entries.Count);
        Assert.Equal("TIE", leaderboard.Entries[^1].Name);
    }

    [Fact]
    public void JsonRoundTripPreservesLeaderboardEntries()
    {
        var entry = new LeaderboardEntry("AMI", 123_450, 9, 77, new DateTimeOffset(2026, 12, 20, 12, 30, 0, TimeSpan.Zero), 12345, false);
        var leaderboard = new Leaderboard(new[] { entry });

        var restored = Leaderboard.FromJson(leaderboard.ToJson());

        Assert.Equal(entry, Assert.Single(restored.Entries));
    }

    [Fact]
    public void InvalidJsonLoadsAnEmptyLeaderboard()
    {
        var leaderboard = Leaderboard.FromJson("not json");

        Assert.Empty(leaderboard.Entries);
    }

    [Fact]
    public void JsonWithNullEntriesLoadsAnEmptyLeaderboard()
    {
        var leaderboard = Leaderboard.FromJson("{\"version\":1,\"highScores\":[null]}");

        Assert.Empty(leaderboard.Entries);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData("AB")]
    [InlineData("ABCDEFGHIJK")]
    public void EntriesRequireNamesBetweenThreeAndTenCharacters(string name)
    {
        Assert.Throws<ArgumentException>(() => Entry(name, 100));
    }

    private static LeaderboardEntry Entry(string name, long score, bool assisted = false) =>
        new(name, score, 1, 0, DateTimeOffset.UnixEpoch, 1, assisted);
}