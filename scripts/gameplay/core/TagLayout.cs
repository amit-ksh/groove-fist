using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>
/// Screen-space tag layout. Only the targeted enemy shows its tag (BUILD_PLAN Step 21), so tags never overlap and
/// the one rule left is GDD 6's margin: a tag near the edge slides back inside the screen.
/// </summary>
public static class TagLayout
{
    public const float ScreenMargin = 24f;

    /// <summary>The shift that keeps a box centred on (x, y) inside the screen margin; zero when it already fits.</summary>
    public static (float X, float Y) KeepOnScreen(float x, float y, float width, float height, float screenWidth,
        float screenHeight) =>
        (Clamp(x, width, screenWidth) - x, Clamp(y, height, screenHeight) - y);

    private static float Clamp(float centre, float size, float screen)
    {
        var half = size / 2f;
        var low = ScreenMargin + half;
        var high = screen - ScreenMargin - half;
        return low > high ? screen / 2f : Math.Clamp(centre, low, high);
    }
}
