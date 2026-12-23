using GrooveFist.Gameplay.Core;
using Xunit;

namespace GrooveFist.Tests;

public class PlayerRosterTests
{
    [Fact]
    public void NamesIgnoreCaseAndKeepTheirFirstCasing()
    {
        var roster = new PlayerRoster();
        Assert.Null(roster.Find("Amit"));

        Assert.Equal("Amit", roster.Add("  Amit "));

        Assert.Equal("Amit", roster.Find("AMIT"));
        Assert.Equal("Amit", roster.Add("amit"));
        Assert.Single(roster.All);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ElevenChars")]
    [InlineData("   ")]
    [InlineData(null)]
    public void InvalidNamesAreNotAdded(string? name)
    {
        var roster = new PlayerRoster();

        Assert.Null(roster.Add(name));
        Assert.Empty(roster.All);
    }

    [Fact]
    public void PlayersAndTheLastPlayerSurviveASaveRoundTrip()
    {
        var data = new SaveData { LastPlayer = "Amit" };
        data.Players.Add("Amit");

        var loaded = SaveData.FromJson(data.ToJson());

        Assert.Equal("Amit", loaded.Players.Find("amit"));
        Assert.Equal("Amit", loaded.LastPlayer);
        Assert.Equal("Amit", loaded.Copy().Players.Find("AMIT"));
    }

    [Fact]
    public void Step34AccountsKeepTheirNamesAndDropTheirPasswordHashes()
    {
        const string json = """
            { "version": 1, "highScores": [ { "name": "Board", "score": 700, "survived": 3, "bestStreak": 4,
              "achievedAt": "2026-12-20T10:00:00+00:00", "seed": 7, "assisted": false } ],
              "players": [ { "name": "Amit", "salt": "c2FsdA==", "hash": "aGFzaA==", "iterations": 100000 }, 42, "Neo" ] }
            """;

        var loaded = SaveData.FromJson(json);

        Assert.Equal(700, loaded.HighScores.Entries[0].Score);
        Assert.Equal("Amit", loaded.Players.Find("amit"));
        Assert.Equal("Neo", loaded.Players.Find("neo"));
        // Names already on the top 10 count as existing players too.
        Assert.Equal("Board", loaded.Players.Find("BOARD"));
        Assert.DoesNotContain("hash", loaded.ToJson());
    }
}
