using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RoninRumble.Gameplay.Core;

/// <summary>
/// Everything in user://save.json (TECH_DESIGN section 10). Sections are read independently, so a damaged
/// Daily or stats block never costs the player their top 10. Version stays 1: every new field is optional.
/// </summary>
public sealed class SaveData
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public Leaderboard HighScores { get; private set; } = new();
    public Leaderboard DailyScores { get; private set; } = new();
    public string? DailyDate { get; private set; }
    public string? LastDailyAttempt { get; private set; }
    public bool TutorialDone { get; set; }

    /// <summary>GDD 13.2: the lock-on hint shows once, the first time enemies crowd together.</summary>
    public bool TargetHintShown { get; set; }
    public int Runs { get; private set; }
    public long TotalKills { get; private set; }

    public SaveData Copy() => new()
    {
        HighScores = new Leaderboard(HighScores.Entries),
        DailyScores = new Leaderboard(DailyScores.Entries),
        DailyDate = DailyDate,
        LastDailyAttempt = LastDailyAttempt,
        TutorialDone = TutorialDone,
        TargetHintShown = TargetHintShown,
        Runs = Runs,
        TotalKills = TotalKills
    };

    /// <summary>Only today's Daily board is shown; older days drop off.</summary>
    public IReadOnlyList<LeaderboardEntry> DailyScoresFor(DateOnly utcDay) =>
        DailyDate == DailySeed.Key(utcDay) ? DailyScores.Entries : Array.Empty<LeaderboardEntry>();

    public bool AttemptedDaily(DateOnly utcDay) => LastDailyAttempt == DailySeed.Key(utcDay);

    /// <summary>Recorded when the run starts, so quitting the first attempt still uses it up.</summary>
    public void MarkDailyAttempt(DateOnly utcDay) => LastDailyAttempt = DailySeed.Key(utcDay);

    public bool TrySubmitDaily(LeaderboardEntry entry, DateOnly utcDay)
    {
        var key = DailySeed.Key(utcDay);
        if (DailyDate != key)
        {
            DailyDate = key;
            DailyScores = new Leaderboard();
        }

        return DailyScores.TryAdd(entry);
    }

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
            ["daily"] = new JsonObject
            {
                ["date"] = DailyDate,
                ["scores"] = JsonSerializer.SerializeToNode(DailyScores.Entries, JsonOptions)
            },
            ["lastDailyAttempt"] = LastDailyAttempt,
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
            if (root.TryGetProperty("daily", out var daily) && daily.ValueKind == JsonValueKind.Object)
            {
                data.DailyDate = ReadString(daily, "date");
                data.DailyScores = data.DailyDate is null ? new Leaderboard() : ReadBoard(daily, "scores");
            }

            data.LastDailyAttempt = ReadString(root, "lastDailyAttempt");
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

    private static string? ReadString(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
