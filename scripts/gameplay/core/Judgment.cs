using System;

namespace RoninRumble.Gameplay.Core;

public enum Judgment
{
    Perfect,
    Great,
    Good,
    Miss
}

/// <summary>GDD 4.2 timing windows, centred on an enemy's arrival. Assist widens them by <see cref="AssistScale"/>.</summary>
public static class Judge
{
    public const double PerfectSeconds = 0.045;
    public const double GreatSeconds = 0.090;
    public const double GoodSeconds = 0.135;
    public const double AssistScale = 1.35;

    /// <param name="offsetSeconds">Press time minus arrival time: negative is early.</param>
    public static Judgment Of(double offsetSeconds, double windowScale = 1d)
    {
        var offset = Math.Abs(offsetSeconds) / windowScale;
        return offset <= PerfectSeconds ? Judgment.Perfect
            : offset <= GreatSeconds ? Judgment.Great
            : offset <= GoodSeconds ? Judgment.Good
            : Judgment.Miss;
    }

    /// <summary>How late a press may still hit; past this the enemy strikes the hero.</summary>
    public static double LateLimit(double windowScale = 1d) => GoodSeconds * windowScale;

    public static int Value(Judgment judgment) => judgment switch
    {
        Judgment.Perfect => 300,
        Judgment.Great => 200,
        Judgment.Good => 100,
        _ => 0
    };
}
