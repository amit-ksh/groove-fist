using System;

namespace RoninRumble.Fx.Core;

/// <summary>
/// Chooses the 3D render scale from measured GPU frame times so the game holds 60 FPS on weak GPUs
/// and stays at native resolution on everything else. Averages one-second windows: lowers the scale
/// after one slow window, raises it only after several fast ones, so it never oscillates.
/// </summary>
public sealed class RenderScaleGovernor
{
    public const float MinScale = 0.6f;
    public const float MaxScale = 1f;
    public const float Step = 0.1f;
    public const double BudgetMs = 15.5;
    public const double WindowSeconds = 1d;
    public const int FastWindowsToRaise = 3;

    // One step up from the minimum adds at most (0.7 / 0.6)^2 = 1.36x the pixels, so only raise
    // when even that growth would stay inside the budget.
    public const double RaiseBelowMs = BudgetMs / 1.4;

    private double _windowElapsed;
    private double _windowTotalMs;
    private int _windowFrames;
    private int _fastWindows;

    public float Scale { get; private set; } = MaxScale;

    /// <summary>Adds one frame. Returns true when <see cref="Scale"/> changed.</summary>
    public bool Sample(double gpuMs, double realDeltaSeconds)
    {
        if (!double.IsFinite(gpuMs) || gpuMs <= 0d || !double.IsFinite(realDeltaSeconds) || realDeltaSeconds < 0d)
        {
            return false;
        }

        _windowTotalMs += gpuMs;
        _windowFrames++;
        _windowElapsed += realDeltaSeconds;
        if (_windowElapsed < WindowSeconds)
        {
            return false;
        }

        var average = _windowTotalMs / _windowFrames;
        _windowElapsed = 0d;
        _windowTotalMs = 0d;
        _windowFrames = 0;
        var previous = Scale;
        if (average > BudgetMs)
        {
            _fastWindows = 0;
            Scale = MathF.Max(MinScale, Round(Scale - Step));
        }
        else if (average < RaiseBelowMs && ++_fastWindows >= FastWindowsToRaise)
        {
            _fastWindows = 0;
            Scale = MathF.Min(MaxScale, Round(Scale + Step));
        }
        else if (average >= RaiseBelowMs)
        {
            _fastWindows = 0;
        }

        return Scale != previous;
    }

    private static float Round(float scale) => MathF.Round(scale * 10f) / 10f;
}
