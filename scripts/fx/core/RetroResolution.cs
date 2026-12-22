using System;

namespace RoninRumble.Fx.Core;

/// <summary>Size of one screen pixel of the retro pass: whole device pixels, keeping at least 360 lines (a light pixel feel; 240 read as too coarse).</summary>
public static class RetroResolution
{
    public const int MinimumLines = 360;

    public static int PixelSize(int viewportHeight) => Math.Max(1, viewportHeight / MinimumLines);
}
