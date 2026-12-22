using System;
using System.Text.Json.Serialization;

namespace RoninRumble.Gameplay.Core;

public sealed record LeaderboardEntry
{
    public LeaderboardEntry(
        string name,
        long score,
        int survivedSeconds,
        int bestStreak,
        DateTimeOffset achievedAt,
        long seed,
        bool assisted)
    {
        ArgumentNullException.ThrowIfNull(name);
        var normalizedName = name.Trim();
        if (normalizedName.Length is < 3 or > 10)
        {
            throw new ArgumentException("Leaderboard names must be 3 to 10 characters.", nameof(name));
        }

        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score));
        }

        if (survivedSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(survivedSeconds));
        }

        if (bestStreak < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bestStreak));
        }

        Name = normalizedName;
        Score = score;
        SurvivedSeconds = survivedSeconds;
        BestStreak = bestStreak;
        AchievedAt = achievedAt;
        Seed = seed;
        Assisted = assisted;
    }

    public string Name { get; }
    public long Score { get; }
    /// <summary>How long the run lasted. Entries saved before Step 29 counted waves instead and load as 0 (shown as -).</summary>
    [JsonPropertyName("survived")]
    public int SurvivedSeconds { get; }
    public int BestStreak { get; }
    public DateTimeOffset AchievedAt { get; }
    public long Seed { get; }
    public bool Assisted { get; }
}