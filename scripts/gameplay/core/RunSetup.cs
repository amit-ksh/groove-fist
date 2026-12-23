namespace GrooveFist.Gameplay.Core;

/// <summary>How the next run starts. The menu chooses it; Retry repeats it without the countdown.</summary>
/// <param name="Ranked">Whether the score can enter the leaderboard (Endless without Assist).</param>
public sealed record RunSetup(GameMode Mode, bool Countdown, bool Ranked)
{
    public const float AssistApproachFactor = 1.3f;

    /// <summary>Assist mode: slower enemies and dynamic easing; such runs are marked and never ranked.</summary>
    public bool Assisted { get; init; }

    /// <summary>GDD 8.3/14: Assist applies to Endless only, never to the tutorial.</summary>
    public RunSetup WithAssist(bool assistOn) =>
        assistOn && Mode == GameMode.Endless ? this with { Assisted = true, Ranked = false } : this;

    public static readonly RunSetup Default = new(GameMode.Endless, false, true);

    /// <summary>The tutorial holds the difficulty clock instead of letting it run.</summary>
    public bool HoldsClock => Mode == GameMode.Tutorial;

    public RunSetup ForRetry() => this with { Countdown = false, Ranked = Mode == GameMode.Endless && !Assisted };

    public static RunSetup Endless() => new(GameMode.Endless, true, true);

    public static RunSetup Tutorial() => new(GameMode.Tutorial, false, false);
}
