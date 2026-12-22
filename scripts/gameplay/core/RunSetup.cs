using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>How the next run starts. The menu chooses it; Retry repeats it without the countdown.</summary>
/// <param name="Seed">0 picks a random seed.</param>
/// <param name="Ranked">Whether the score can enter a leaderboard (Endless, or the first Daily attempt of the day).</param>
public sealed record RunSetup(GameMode Mode, long Seed, int StartSeconds, bool Countdown, bool Ranked)
{
    public const float AssistApproachFactor = 1.3f;

    /// <summary>Assist mode: slower enemies and dynamic easing; such runs are marked and never ranked.</summary>
    public bool Assisted { get; init; }

    /// <summary>GDD 8.3/14: Assist applies to Endless and Practice only, never to the Daily Seed or the tutorial.</summary>
    public RunSetup WithAssist(bool assistOn) =>
        assistOn && Mode is GameMode.Endless or GameMode.Practice ? this with { Assisted = true, Ranked = false } : this;

    public static readonly RunSetup Default = new(GameMode.Endless, 0, 0, false, true);

    /// <summary>Practice and the tutorial hold the difficulty clock instead of letting it run.</summary>
    public bool HoldsClock => Mode is GameMode.Practice or GameMode.Tutorial;

    public RunSetup ForRetry() => this with { Countdown = false, Ranked = Mode == GameMode.Endless && !Assisted };

    public static RunSetup Endless() => new(GameMode.Endless, 0, 0, true, true);

    public static RunSetup Daily(DateOnly utcDate, bool firstAttemptToday) =>
        new(GameMode.Daily, DailySeed.For(utcDate), 0, true, firstAttemptToday);

    /// <summary>Practice at the difficulty of <paramref name="minute"/> minutes into a run, held there.</summary>
    public static RunSetup Practice(int minute) =>
        new(GameMode.Practice, 0, Math.Clamp(minute, 0, MaxPracticeMinute) * 60, true, false);

    public static RunSetup Tutorial() => new(GameMode.Tutorial, 0, 0, false, false);

    public const int MaxPracticeMinute = 10;
}
