using System;

namespace RoninRumble.Fx.Core;

/// <summary>Size of one screen pixel of the retro pass: whole device pixels, keeping at least 240 lines.</summary>
public static class RetroResolution
{
    public const int MinimumLines = 240;

    public static int PixelSize(int viewportHeight) => Math.Max(1, viewportHeight / MinimumLines);
}
