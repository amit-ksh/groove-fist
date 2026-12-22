using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>GDD 9.3: fills per clean kill, triggers when full, lasts eight seconds of real time.</summary>
public sealed class OverdriveMeter
{
    public const double KillCharge = 0.08;
    public const double BigComboCharge = 0.15;
    public const int BigComboGlyphs = 5;
    public const double DurationSeconds = 8d;
    public const double TimeScale = 0.6;

    public double Charge { get; private set; }
    public bool IsActive { get; private set; }
    public double RemainingSeconds { get; private set; }
    public bool IsFull => Charge >= 1d;

    /// <summary>The bar to draw: charge while filling, time left while active.</summary>
    public double DisplayFraction => IsActive ? RemainingSeconds / DurationSeconds : Charge;

    /// <summary>Kills charge the meter only while it is not running.</summary>
    public void RecordKill(int glyphCount)
    {
        if (IsActive || glyphCount < 1)
        {
            return;
        }

        Charge = Math.Min(1d, Charge + (glyphCount >= BigComboGlyphs ? BigComboCharge : KillCharge));
    }

    public bool TryActivate()
    {
        if (IsActive || !IsFull)
        {
            return false;
        }

        IsActive = true;
        Charge = 0d;
        RemainingSeconds = DurationSeconds;
        return true;
    }

    /// <summary>Advances by real seconds. Returns true on the tick that ends Overdrive.</summary>
    public bool Tick(double realSeconds)
    {
        if (!IsActive || !double.IsFinite(realSeconds) || realSeconds <= 0d)
        {
            return false;
        }

        RemainingSeconds = Math.Max(0d, RemainingSeconds - realSeconds);
        return RemainingSeconds == 0d && End();
    }

    /// <summary>A wrong key ends Overdrive immediately. Returns true if it was running.</summary>
    public bool End()
    {
        if (!IsActive)
        {
            return false;
        }

        IsActive = false;
        RemainingSeconds = 0d;
        return true;
    }
}
