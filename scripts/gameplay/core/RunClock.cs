namespace RoninRumble.Gameplay.Core;

/// <summary>Formats run time for the HUD, Game Over and the leaderboards.</summary>
public static class RunClock
{
    /// <summary>"m:ss"; 0 (an entry saved before survival time was recorded) shows as "-".</summary>
    public static string Format(double seconds, bool zeroAsDash = false)
    {
        if (zeroAsDash && seconds <= 0d)
        {
            return "-";
        }

        var whole = (int)System.Math.Max(0d, seconds);
        return $"{whole / 60}:{whole % 60:00}";
    }
}