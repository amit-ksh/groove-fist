using System;
using Godot;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Gameplay;

/// <summary>
/// Owns the run's <see cref="BeatClock"/> (GDD 5). It advances on game time, so hit-stop and Overdrive slow the beat
/// together with the enemies, and it is the clock every arrival and judgement is measured on. It never reads the
/// music; the music only runs at the same tempo.
/// </summary>
public partial class RhythmConductor : Node
{
    /// <summary>Clock samples are kept this long: past the input buffer and chord window at any frame rate.</summary>
    private const double RetainSeconds = 0.5;
    private readonly System.Collections.Generic.List<(double Real, double Game)> _samples = new();
    private int _lastBeat = -1;

    /// <summary>Raised once per whole beat as it passes; the ring pulses on it.</summary>
    public event Action<int>? BeatPassed;

    public BeatClock Clock { get; private set; } = new(128);

    /// <summary>While false the clock stands still (the 3-2-1 countdown).</summary>
    public bool Running { get; set; } = true;

    public double Now => Clock.Now;
    public double Beat => Clock.Beat;
    public double SecondsPerBeat => Clock.SecondsPerBeat;

    public override void _Ready()
    {
        var director = GetNode<DifficultyDirector>("%DifficultyDirector");
        Clock = new BeatClock(director.CurrentSettings.Bpm);
        director.WaveChanged += OnWaveChanged;
        TreeExiting += () => director.WaveChanged -= OnWaveChanged;
    }

    public override void _Process(double delta)
    {
        if (!Running)
        {
            return;
        }

        Clock.Advance(delta);
        var real = Time.GetTicksUsec() / 1_000_000d;
        _samples.Add((real, Clock.Now));
        while (_samples.Count > 2 && _samples[1].Real < real - RetainSeconds)
        {
            _samples.RemoveAt(0);
        }
        var beat = (int)Math.Floor(Clock.Beat);
        if (beat != _lastBeat)
        {
            _lastBeat = beat;
            BeatPassed?.Invoke(beat);
        }
    }

    /// <summary>
    /// Game time at a real-time key-down. Each frame records (real, game) time; a press between two frames maps onto
    /// the earlier frame's game time plus the scaled real time since, never past the next frame's. This holds when the
    /// two clocks drift (hitches, hit-stop, a fixed frame rate), where a plain "now minus age" would not.
    /// </summary>
    public double GameTimeAt(double realTimestamp)
    {
        for (var index = _samples.Count - 1; index >= 0; index--)
        {
            var (real, game) = _samples[index];
            if (real > realTimestamp)
            {
                continue;
            }

            var estimate = game + (realTimestamp - real) * Engine.TimeScale;
            var later = index == _samples.Count - 1 ? Clock.Now : _samples[index + 1].Game;
            return Math.Min(estimate, Math.Max(later, game));
        }

        // Older than every sample (only before the first frames): extrapolate from the oldest.
        return _samples.Count == 0 ? Clock.Now : _samples[0].Game - (_samples[0].Real - realTimestamp) * Engine.TimeScale;
    }
    /// <summary>
    /// A new tempo starts on a bar line past every enemy already walking in, so nothing in flight leaves the grid.
    /// </summary>
    private void OnWaveChanged(RhythmWave wave)
    {
        if (Math.Abs(wave.Bpm - Clock.Bpm) < 0.001)
        {
            return;
        }

        var bar = RhythmChart.BeatsPerBar;
        var clear = Clock.Beat + EnemySpawner.LookaheadBeats + wave.ApproachBeats * 2d;
        Clock.ChangeTempo(wave.Bpm, Math.Ceiling(clear / bar) * bar);
    }
}
