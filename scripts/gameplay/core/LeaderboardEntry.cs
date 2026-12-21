using System;

namespace PulseRonin.Gameplay.Core;

public sealed record LeaderboardEntry
{
    public LeaderboardEntry(
        string name,
        long score,
        int tier,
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

        if (tier < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(tier));
        }

        if (bestStreak < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bestStreak));
        }

        Name = normalizedName;
        Score = score;
        Tier = tier;
        BestStreak = bestStreak;
        AchievedAt = achievedAt;
        Seed = seed;
        Assisted = assisted;
    }

    public string Name { get; }
    public long Score { get; }
    public int Tier { get; }
    public int BestStreak { get; }
    public DateTimeOffset AchievedAt { get; }
    public long Seed { get; }
    public bool Assisted { get; }
}