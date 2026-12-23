using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GrooveFist.Gameplay.Core;

/// <summary>
/// Everything in user://save.json (TECH_DESIGN section 10). Sections are read independently, so a damaged
/// stats block never costs the player their top 10. Version stays 1: every new field is optional.
/// </summary>
public sealed class SaveData
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public Leaderboard HighScores { get; private set; } = new();
    public bool TutorialDone { get; set; }

    /// <summary>Step 34: registered players (salted password hashes) and the name to pre-fill at the next Game Over.</summary>
    public PlayerAccounts Accounts { get; set; } = new();
    public string? LastPlayer { get; set; }

    /// <summary>GDD 13.2: the lock-on hint shows once, the first time enemies crowd together.</summary>
    public bool TargetHintShown { get; set; }
    public int Runs { get; private set; }
    public long TotalKills { get; private set; }

    public SaveData Copy() => new()
    {
        HighScores = new Leaderboard(HighScores.Entries),
        TutorialDone = TutorialDone,
        Accounts = new PlayerAccounts(Accounts.All),
        LastPlayer = LastPlayer,
        TargetHintShown = TargetHintShown,
        Runs = Runs,
        TotalKills = TotalKills
    };

    public void RecordRun(int kills)
    {
        Runs = checked(Runs + 1);
        TotalKills = checked(TotalKills + Math.Max(0, kills));
    }

    public string ToJson()
    {
        var root = new JsonObject
        {
            ["version"] = 1,
            ["highScores"] = JsonSerializer.SerializeToNode(HighScores.Entries, JsonOptions),
            ["players"] = JsonSerializer.SerializeToNode(Accounts.All, JsonOptions),
            ["lastPlayer"] = LastPlayer,
            ["tutorialDone"] = TutorialDone,
            ["targetHintShown"] = TargetHintShown,
            ["stats"] = new JsonObject { ["runs"] = Runs, ["totalKills"] = TotalKills }
        };
        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    public static SaveData FromJson(string? json)
    {
        var data = new SaveData();
        if (string.IsNullOrWhiteSpace(json))
        {
            return data;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return data;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number ||
                !version.TryGetInt32(out var number) || number != 1)
            {
                return data;
            }

            data.HighScores = ReadBoard(root, "highScores");
            data.Accounts = ReadAccounts(root);
            data.LastPlayer = root.TryGetProperty("lastPlayer", out var last) && last.ValueKind == JsonValueKind.String
                ? PlayerAccounts.NormalizeName(last.GetString())
                : null;
            data.TutorialDone = root.TryGetProperty("tutorialDone", out var done) && done.ValueKind == JsonValueKind.True;
            data.TargetHintShown = root.TryGetProperty("targetHintShown", out var hint) && hint.ValueKind == JsonValueKind.True;
            if (root.TryGetProperty("stats", out var stats) && stats.ValueKind == JsonValueKind.Object)
            {
                data.Runs = stats.TryGetProperty("runs", out var runs) && runs.TryGetInt32(out var r) ? Math.Max(0, r) : 0;
                data.TotalKills = stats.TryGetProperty("totalKills", out var kills) && kills.TryGetInt64(out var k) ? Math.Max(0, k) : 0;
            }
        }

        return data;
    }

    /// <summary>Each record is read on its own, so one damaged account never costs the others.</summary>
    private static PlayerAccounts ReadAccounts(JsonElement root)
    {
        var accounts = new List<PlayerAccount>();
        if (root.TryGetProperty("players", out var players) && players.ValueKind == JsonValueKind.Array)
        {
            foreach (var record in players.EnumerateArray())
            {
                try
                {
                    if (record.ValueKind == JsonValueKind.Object &&
                        record.Deserialize<PlayerAccount>(JsonOptions) is { Name: not null, Salt: not null, Hash: not null } account)
                    {
                        accounts.Add(account);
                    }
                }
                catch (JsonException)
                {
                }
            }
        }

        return new PlayerAccounts(accounts);
    }

    private static Leaderboard ReadBoard(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var board) || board.ValueKind != JsonValueKind.Array)
        {
            return new Leaderboard();
        }

        try
        {
            return new Leaderboard(JsonSerializer.Deserialize<List<LeaderboardEntry>>(board.GetRawText(), JsonOptions));
        }
        catch (Exception error) when (error is JsonException or ArgumentException or InvalidOperationException)
        {
            return new Leaderboard();
        }
    }
}
