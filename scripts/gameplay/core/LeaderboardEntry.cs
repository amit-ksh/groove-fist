using System;
using System.Text.Json.Serialization;

namespace RoninRumble.Gameplay.Core;

public sealed record LeaderboardEntry
{
    public LeaderboardEntry(
        string name,
        long score,
        int wave,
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

        if (wave < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(wave));
        }

        if (bestStreak < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bestStreak));
        }

        Name = normalizedName;
        Score = score;
        Wave = wave;
        BestStreak = bestStreak;
        AchievedAt = achievedAt;
        Seed = seed;
        Assisted = assisted;
    }

    public string Name { get; }
    public long Score { get; }
    // Waves were called tiers before v1.1; the save file keeps the old key so existing boards still load.
    [JsonPropertyName("tier")]
    public int Wave { get; }
    public int BestStreak { get; }
    public DateTimeOffset AchievedAt { get; }
    public long Seed { get; }
    public bool Assisted { get; }
}