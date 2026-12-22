using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;

namespace RoninRumble.Gameplay.Core;

public sealed class Leaderboard
{
    public const int MaximumEntries = 10;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly List<LeaderboardEntry> _entries;
    private readonly ReadOnlyCollection<LeaderboardEntry> _entriesView;

    public Leaderboard(IEnumerable<LeaderboardEntry>? entries = null)
    {
        _entries = entries is null
            ? new List<LeaderboardEntry>()
            : entries.Where(entry => entry is not null && !entry.Assisted)
                .OrderByDescending(entry => entry.Score)
                .Take(MaximumEntries)
                .ToList();
        _entriesView = _entries.AsReadOnly();
    }

    public IReadOnlyList<LeaderboardEntry> Entries => _entriesView;

    public bool TryAdd(LeaderboardEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.Assisted || _entries.Count == MaximumEntries && entry.Score < _entries[^1].Score)
        {
            return false;
        }

        var index = _entries.FindIndex(existing => entry.Score >= existing.Score);
        if (index < 0)
        {
            _entries.Add(entry);
        }
        else
        {
            _entries.Insert(index, entry);
        }

        if (_entries.Count > MaximumEntries)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }

        return _entries.Contains(entry);
    }

    public string ToJson() => JsonSerializer.Serialize(new LeaderboardDocument(1, _entries), JsonOptions);

    public static Leaderboard FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("version", out var version) ||
                version.GetInt32() != 1 ||
                !document.RootElement.TryGetProperty("highScores", out var highScores))
            {
                return new Leaderboard();
            }

            var entries = JsonSerializer.Deserialize<List<LeaderboardEntry>>(highScores.GetRawText(), JsonOptions);
            return new Leaderboard(entries);
        }
        catch (JsonException)
        {
            return new Leaderboard();
        }
        catch (ArgumentException)
        {
            return new Leaderboard();
        }
        catch (InvalidOperationException)
        {
            return new Leaderboard();
        }
    }

    private sealed record LeaderboardDocument(int Version, IReadOnlyList<LeaderboardEntry> HighScores);
}