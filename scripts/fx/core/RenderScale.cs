using System;

namespace RoninRumble.Fx.Core;

/// <summary>
/// The 3D render scale for a window height. Up to <see cref="NativeLines"/> the world renders at native
/// resolution; above it, at about that many lines, upscaled with FSR 1 (which keeps tags and edges sharp).
/// Integrated GPUs hold 60 FPS at that cost; the UI always draws at native resolution.
/// </summary>
public static class RenderScale
{
    public const int NativeLines = 720;

    public static float For(int viewportHeight) =>
        viewportHeight <= NativeLines ? 1f : MathF.Round((float)NativeLines / viewportHeight, 2);
}
