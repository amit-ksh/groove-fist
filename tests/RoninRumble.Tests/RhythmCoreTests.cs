using System;
using System.Collections.Generic;
using System.Linq;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;
using Xunit;

namespace RoninRumble.Tests;

public sealed class LanesTests
{
    [Theory]
    [InlineData(new[] { GameKey.Up }, 0)]
    [InlineData(new[] { GameKey.Up, GameKey.Right }, 1)]
    [InlineData(new[] { GameKey.Right }, 2)]
    [InlineData(new[] { GameKey.Right, GameKey.Down }, 3)]
    [InlineData(new[] { GameKey.Down }, 4)]
    [InlineData(new[] { GameKey.Left, GameKey.Down }, 5)]
    [InlineData(new[] { GameKey.Left }, 6)]
    [InlineData(new[] { GameKey.Left, GameKey.Up }, 7)]
    public void KeysMapToTheirLane(GameKey[] keys, int lane)
    {
        Assert.Equal(lane, Lanes.FromKeys(keys));
        Assert.Equal(keys.OrderBy(k => k), Lanes.Keys(lane).OrderBy(k => k));
    }

    [Theory]
    [InlineData(new GameKey[0])]
    [InlineData(new[] { GameKey.Up, GameKey.Down })]
    [InlineData(new[] { GameKey.Left, GameKey.Right })]
    [InlineData(new[] { GameKey.Up, GameKey.Left, GameKey.Right })]
    public void OppositeOrMissingKeysStrikeNoLane(GameKey[] keys)
    {
        Assert.Null(Lanes.FromKeys(keys));
    }

    [Fact]
    public void DirectionsRunClockwiseFromNorth()
    {
        var (x, z) = Lanes.Direction(0);
        Assert.Equal(0f, x, 4);
        Assert.Equal(-1f, z, 4);
        (x, z) = Lanes.Direction(2);
        Assert.Equal(1f, x, 4);
        Assert.Equal(0f, z, 4);
        Assert.Equal(0, Lanes.Offset(7, 1));
        Assert.Equal(6, Lanes.Offset(0, -2));
        Assert.True(Lanes.IsDiagonal(3));
        Assert.False(Lanes.IsDiagonal(4));
    }
}

public sealed class BeatClockTests
{
    [Fact]
    public void BeatsFollowTheTempo()
    {
        var clock = new BeatClock(120);
        clock.Advance(1.25);
        Assert.Equal(2.5, clock.Beat, 6);
        Assert.Equal(4d, clock.TimeOf(8), 6);
        Assert.Equal(0.5, clock.SecondsPerBeat, 6);
    }

    [Fact]
    public void ATempoChangeKeepsEveryEarlierBeatInPlace()
    {
        var clock = new BeatClock(120);
        var beforeChange = clock.TimeOf(12);
        clock.ChangeTempo(60, atBeat: 16);
        Assert.Equal(beforeChange, clock.TimeOf(12), 6);
        Assert.Equal(8d, clock.TimeOf(16), 6);
        Assert.Equal(10d, clock.TimeOf(18), 6);
        clock.Advance(9d);
        Assert.Equal(60d, clock.Bpm, 6);
        Assert.Equal(17d, clock.Beat, 6);
        Assert.Equal(10d, clock.TimeOf(18), 6);
    }

    [Fact]
    public void TempoChangesMustBeInTheFuture()
    {
        var clock = new BeatClock(128);
        clock.Advance(2d);
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.ChangeTempo(140, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BeatClock(0));
    }
}

public sealed class JudgeTests
{
    [Theory]
    [InlineData(0.0, Judgment.Perfect)]
    [InlineData(-0.045, Judgment.Perfect)]
    [InlineData(0.07, Judgment.Great)]
    [InlineData(-0.12, Judgment.Good)]
    [InlineData(0.136, Judgment.Miss)]
    public void OffsetsAreJudgedByWindow(double offset, Judgment expected)
    {
        Assert.Equal(expected, Judge.Of(offset));
    }

    [Fact]
    public void AssistWidensEveryWindow()
    {
        Assert.Equal(Judgment.Good, Judge.Of(0.16, Judge.AssistScale));
        Assert.Equal(Judgment.Perfect, Judge.Of(0.06, Judge.AssistScale));
        Assert.True(Judge.LateLimit(Judge.AssistScale) > Judge.LateLimit());
    }
}

public sealed class RhythmChartTests
{
    private static readonly RhythmWave Calm = new(1, 128, 8, 1.5, 0, 0, 0, 4);
    private static readonly RhythmWave Busy = new(9, 140, 3, 6, 0.5, 0.35, 0.6, 8);

    [Fact]
    public void FractionalDensityAlternatesBars()
    {
        var notes = Chart(Calm, bars: 4, seed: 1);
        Assert.Equal(6, notes.Count);
    }

    [Fact]
    public void CalmWavesStayOnStraightLanesAndWholeBeats()
    {
        var notes = Chart(Calm, bars: 40, seed: 2);
        Assert.All(notes, n => Assert.False(Lanes.IsDiagonal(n.Lane)));
        Assert.All(notes, n => Assert.Equal(0d, n.Beat % 1d));
    }

    [Fact]
    public void NoLaneIsReusedWithinABeat()
    {
        foreach (var seed in Enumerable.Range(1, 20))
        {
            var notes = Chart(Busy, bars: 30, seed);
            foreach (var lane in notes.GroupBy(n => n.Lane))
            {
                var beats = lane.Select(n => n.Beat).OrderBy(b => b).ToArray();
                for (var i = 1; i < beats.Length; i++)
                {
                    Assert.True(beats[i] - beats[i - 1] >= 1d, $"seed {seed}: lane {lane.Key} at {beats[i - 1]} and {beats[i]}");
                }
            }
        }
    }

    [Fact]
    public void BusyWavesUseOffbeatsDiagonalsAndDoubles()
    {
        var notes = Chart(Busy, bars: 40, seed: 3);
        Assert.Contains(notes, n => n.Beat % 1d != 0d);
        Assert.Contains(notes, n => Lanes.IsDiagonal(n.Lane));
        Assert.Contains(notes.GroupBy(n => n.Beat), g => g.Count() == 2);
    }

    [Fact]
    public void TheSameSeedWritesTheSameChart()
    {
        Assert.Equal(Chart(Busy, 10, 7), Chart(Busy, 10, 7));
        Assert.NotEqual(Chart(Busy, 10, 7), Chart(Busy, 10, 8));
    }

    [Fact]
    public void TypesFollowTheirWeights()
    {
        var chart = new RhythmChart(new Random(4));
        var notes = new List<ChartNote>();
        for (var bar = 0; bar < 200; bar++)
        {
            chart.NextBar(bar * 4, Calm with { NotesPerBar = 2 }, new[] { 3f, 1f }, notes);
        }

        var heavy = notes.Count(n => n.Type == 1) / (double)notes.Count;
        Assert.InRange(heavy, 0.15, 0.35);
    }

    [Fact]
    public void AReservedLaneStaysClear()
    {
        var chart = new RhythmChart(new Random(5));
        for (var lane = 0; lane < Lanes.Count; lane += 2)
        {
            if (lane != 4)
            {
                chart.Reserve(lane, 3.5);
            }
        }

        var notes = new List<ChartNote>();
        chart.NextBar(0, Calm with { NotesPerBar = 1 }, new[] { 1f }, notes);
        Assert.All(notes.Where(n => n.Beat < 4.5), n => Assert.Equal(4, n.Lane));
    }

    private static List<ChartNote> Chart(RhythmWave wave, int bars, int seed)
    {
        var chart = new RhythmChart(new Random(seed));
        var notes = new List<ChartNote>();
        for (var bar = 0; bar < bars; bar++)
        {
            chart.NextBar(bar * RhythmChart.BeatsPerBar, wave, new[] { 1f }, notes);
        }

        return notes;
    }
}
