using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>
/// The game's own beat (GDD 5): seconds on the run's game clock mapped to beats at a tempo. A tempo change is
/// scheduled at a future beat, so the time of every beat before it, including every enemy already walking in,
/// keeps its place on the grid; beats after it follow the new tempo.
/// </summary>
public sealed class BeatClock
{
    private double _anchorTime;
    private double _anchorBeat;
    private double? _changeBeat;
    private double _changeBpm;

    public BeatClock(double bpm)
    {
        Bpm = Validate(bpm);
    }

    public double Now { get; private set; }
    public double Bpm { get; private set; }
    public double SecondsPerBeat => 60d / Bpm;
    public double Beat => BeatAt(Now);

    public void Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        Now += seconds;
        if (_changeBeat is { } beat && Now >= TimeOf(beat))
        {
            _anchorTime = TimeOf(beat);
            _anchorBeat = beat;
            Bpm = _changeBpm;
            _changeBeat = null;
        }
    }

    /// <summary>From <paramref name="atBeat"/> on, the clock runs at <paramref name="bpm"/>. Replaces any pending change.</summary>
    public void ChangeTempo(double bpm, double atBeat)
    {
        Validate(bpm);
        if (!double.IsFinite(atBeat) || atBeat < Beat)
        {
            throw new ArgumentOutOfRangeException(nameof(atBeat), "A tempo change must be in the future.");
        }

        _changeBeat = atBeat;
        _changeBpm = bpm;
    }

    /// <summary>When <paramref name="beat"/> falls (or fell), including a scheduled tempo change.</summary>
    public double TimeOf(double beat)
    {
        if (_changeBeat is { } change && beat > change)
        {
            return TimeAtCurrentTempo(change) + (beat - change) * 60d / _changeBpm;
        }

        return TimeAtCurrentTempo(beat);
    }

    public double BeatAt(double time)
    {
        if (_changeBeat is { } change && time > TimeAtCurrentTempo(change))
        {
            return change + (time - TimeAtCurrentTempo(change)) * _changeBpm / 60d;
        }

        return _anchorBeat + (time - _anchorTime) / SecondsPerBeat;
    }

    private double TimeAtCurrentTempo(double beat) => _anchorTime + (beat - _anchorBeat) * SecondsPerBeat;

    private static double Validate(double bpm) =>
        double.IsFinite(bpm) && bpm is >= 30d and <= 300d ? bpm : throw new ArgumentOutOfRangeException(nameof(bpm));
}
