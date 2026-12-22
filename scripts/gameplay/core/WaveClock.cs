using System;

namespace RoninRumble.Gameplay.Core;

public sealed class WaveClock
{
    public const double DefaultWaveDurationSeconds = 45d;

    private readonly double _waveDurationSeconds;
    private double _elapsedSeconds;

    public WaveClock(double waveDurationSeconds = DefaultWaveDurationSeconds, int startWave = 1)
    {
        if (startWave < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(startWave));
        }

        CurrentWave = startWave;
        if (!double.IsFinite(waveDurationSeconds) || waveDurationSeconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(waveDurationSeconds));
        }

        _waveDurationSeconds = waveDurationSeconds;
    }

    public event Action<int>? WaveChanged;

    public int CurrentWave { get; private set; }
    public double Progress => _elapsedSeconds / _waveDurationSeconds;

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

        while (_elapsedSeconds >= _waveDurationSeconds)
        {
            _elapsedSeconds -= _waveDurationSeconds;
            CurrentWave = checked(CurrentWave + 1);
            WaveChanged?.Invoke(CurrentWave);
        }
    }

    public void SkipWave()
    {
        _elapsedSeconds = 0d;
        CurrentWave = checked(CurrentWave + 1);
        WaveChanged?.Invoke(CurrentWave);
    }
}