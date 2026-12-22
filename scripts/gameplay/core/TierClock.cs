using System;

namespace PulseRonin.Gameplay.Core;

public sealed class TierClock
{
    public const double DefaultTierDurationSeconds = 45d;

    private readonly double _tierDurationSeconds;
    private double _elapsedSeconds;

    public TierClock(double tierDurationSeconds = DefaultTierDurationSeconds, int startTier = 1)
    {
        if (startTier < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(startTier));
        }

        CurrentTier = startTier;
        if (!double.IsFinite(tierDurationSeconds) || tierDurationSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(tierDurationSeconds));
        }

        _tierDurationSeconds = tierDurationSeconds;
    }

    public event Action<int>? TierChanged;

    public int CurrentTier { get; private set; }
    public double Progress => _elapsedSeconds / _tierDurationSeconds;

    public void Advance(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        _elapsedSeconds += deltaSeconds;
        if (!double.IsFinite(_elapsedSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
        }

        while (_elapsedSeconds >= _tierDurationSeconds)
        {
            _elapsedSeconds -= _tierDurationSeconds;
            CurrentTier = checked(CurrentTier + 1);
            TierChanged?.Invoke(CurrentTier);
        }
    }

    public void SkipTier()
    {
        _elapsedSeconds = 0d;
        CurrentTier = checked(CurrentTier + 1);
        TierChanged?.Invoke(CurrentTier);
    }
}