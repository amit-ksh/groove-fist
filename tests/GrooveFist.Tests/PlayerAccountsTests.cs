using System;
using System.Linq;
using GrooveFist.Gameplay.Core;
using Xunit;

namespace GrooveFist.Tests;

public class PlayerAccountsTests
{
    [Fact]
    public void ANewNameIsClaimedByItsPasswordAndNamesIgnoreCase()
    {
        var accounts = new PlayerAccounts();
        Assert.Null(accounts.Find("Amit"));

        Assert.Equal(RegisterResult.Created, accounts.Register("  Amit ", "disco"));

        Assert.Equal("Amit", accounts.Find("AMIT"));
        Assert.Equal(RegisterResult.NameTaken, accounts.Register("amit", "other"));
        Assert.True(accounts.Verify("amit", "disco"));
        Assert.False(accounts.Verify("Amit", "Disco"));
        Assert.False(accounts.Verify("Nobody", "disco"));
    }

    [Theory]
    [InlineData("ab", "disco", RegisterResult.InvalidName)]
    [InlineData("ElevenChars", "disco", RegisterResult.InvalidName)]
    [InlineData("Amit", "abc", RegisterResult.InvalidPassword)]
    [InlineData("Amit", null, RegisterResult.InvalidPassword)]
    public void NamesAndPasswordsAreValidated(string name, string? password, RegisterResult expected)
    {
        Assert.Equal(expected, new PlayerAccounts().Register(name, password));
    }

    [Fact]
    public void PasswordsAreStoredSaltedAndHashedNeverInPlainText()
    {
        var accounts = new PlayerAccounts();
        accounts.Register("One", "samepass");
        accounts.Register("Two", "samepass");
        var data = new SaveData();
        data.Accounts = accounts;

        var json = data.ToJson();

        Assert.DoesNotContain("samepass", json, StringComparison.Ordinal);
        var all = accounts.All;
        Assert.Equal(2, all.Count);
        foreach (var account in all)
        {
            Assert.Equal(PlayerAccounts.Iterations, account.Iterations);
        }

        // The same password under two names must not produce the same hash (each has its own salt).
        Assert.NotEqual(accounts.All.ToArray()[0].Hash, accounts.All.ToArray()[1].Hash);
    }

    [Fact]
    public void AccountsAndTheLastPlayerSurviveASaveRoundTrip()
    {
        var data = new SaveData { LastPlayer = "Amit" };
        data.Accounts.Register("Amit", "disco");

        var loaded = SaveData.FromJson(data.ToJson());

        Assert.True(loaded.Accounts.Verify("amit", "disco"));
        Assert.Equal("Amit", loaded.LastPlayer);
        Assert.True(loaded.Copy().Accounts.Verify("Amit", "disco"));
    }

    [Fact]
    public void DamagedAccountRecordsAreDroppedAndTheTopTenStillLoads()
    {
        const string json = """
            { "version": 1, "highScores": [ { "name": "KEEP", "score": 700, "survived": 3, "bestStreak": 4,
              "achievedAt": "2026-12-20T10:00:00+00:00", "seed": 7, "assisted": false } ],
              "players": [ { "name": "Bad", "salt": "not base64!", "hash": "x", "iterations": 5 }, 42 ] }
            """;

        var loaded = SaveData.FromJson(json);

        Assert.Equal(700, loaded.HighScores.Entries[0].Score);
        Assert.Empty(loaded.Accounts.All);
    }
}
