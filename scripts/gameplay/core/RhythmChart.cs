using System;
using System.Collections.Generic;

namespace RoninRumble.Gameplay.Core;

/// <param name="Beat">Arrival beat at the ring.</param>
/// <param name="Type">Index into the wave's enemy type list.</param>
public readonly record struct ChartNote(double Beat, int Lane, int Type);

/// <summary>
/// GDD 6: writes the run's chart a bar (4 beats, 8 half-beat slots) at a time from one seeded stream. Downbeats are
/// preferred, half-beats come with the wave's off-beat chance, lanes flow 1–3 steps round the circle, and no lane
/// is reused within a beat. Diagonals and doubles appear only as the wave allows.
/// </summary>
public sealed class RhythmChart
{
    public const int BeatsPerBar = 4;
    private const int Slots = BeatsPerBar * 2;
    private static readonly double[] DownbeatWeights = { 1.0, 0.8, 0.9, 0.8 };
    private static readonly int[] StepWeights = { 3, 2, 1 };

    private readonly Random _random;
    private readonly double[] _laneLastBeat = new double[Lanes.Count];
    private readonly double[] _slotWeights = new double[Slots];
    private readonly List<int> _slots = new(Slots);
    private int _lastLane;
    private double _carry;

    public RhythmChart(Random random)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
        Array.Fill(_laneLastBeat, double.NegativeInfinity);
        _lastLane = _random.Next(Lanes.Count);
    }

    /// <summary>Appends the notes of the bar starting at <paramref name="barStartBeat"/> to <paramref name="output"/>.</summary>
    /// <param name="typeWeights">Spawn weights of the wave's enemy types; one entry means no draw.</param>
    public void NextBar(double barStartBeat, RhythmWave wave, IReadOnlyList<float> typeWeights, List<ChartNote> output)
    {
        ArgumentNullException.ThrowIfNull(typeWeights);
        ArgumentNullException.ThrowIfNull(output);
        var wanted = wave.NotesPerBar + _carry;
        var count = Math.Clamp((int)Math.Floor(wanted), 0, Slots);
        _carry = wanted - Math.Floor(wanted);

        ChooseSlots(count, wave.OffbeatChance);
        foreach (var slot in _slots)
        {
            var beat = barStartBeat + slot * 0.5d;
            var lane = NextLane(beat, wave.DiagonalChance);
            if (lane is not { } first)
            {
                continue;
            }

            output.Add(new ChartNote(beat, first, PickType(typeWeights)));
            if (_random.NextDouble() < wave.DoubleChance && PartnerLane(first, beat) is { } second)
            {
                output.Add(new ChartNote(beat, second, PickType(typeWeights)));
            }
        }
    }

    /// <summary>Reserves a lane until <paramref name="beat"/> (one beat of clearance after), e.g. for a returning Bruiser.</summary>
    public void Reserve(int lane, double beat) =>
        _laneLastBeat[Lanes.Wrap(lane)] = Math.Max(_laneLastBeat[Lanes.Wrap(lane)], beat);

    private void ChooseSlots(int count, double offbeatChance)
    {
        _slots.Clear();
        for (var slot = 0; slot < Slots; slot++)
        {
            _slotWeights[slot] = slot % 2 == 0 ? DownbeatWeights[slot / 2] : offbeatChance * 0.9;
        }

        for (var picked = 0; picked < count; picked++)
        {
            var total = 0d;
            foreach (var weight in _slotWeights)
            {
                total += weight;
            }

            if (total <= 0d)
            {
                break;
            }

            var roll = _random.NextDouble() * total;
            for (var slot = 0; slot < Slots; slot++)
            {
                if (_slotWeights[slot] <= 0d)
                {
                    continue;
                }

                roll -= _slotWeights[slot];
                if (roll <= 0d || slot == Slots - 1)
                {
                    _slots.Add(slot);
                    _slotWeights[slot] = 0d;
                    break;
                }
            }
        }

        _slots.Sort();
    }

    private int? NextLane(double beat, double diagonalChance)
    {
        var allowDiagonal = _random.NextDouble() < diagonalChance;
        var sign = _random.Next(2) == 0 ? -1 : 1;
        var firstStep = 1 + PickIndex(StepWeights);
        // Try the drawn step first, then every other lane, nearest first, so a crowded bar still finds room.
        for (var attempt = 0; attempt < Lanes.Count * 2; attempt++)
        {
            var step = firstStep + attempt / 2 * (attempt % 2 == 0 ? 1 : -1);
            var lane = Lanes.Offset(_lastLane, sign * step);
            if (!allowDiagonal && Lanes.IsDiagonal(lane))
            {
                lane = Lanes.Offset(lane, sign);
            }

            if (beat - _laneLastBeat[lane] >= 1d)
            {
                _lastLane = lane;
                _laneLastBeat[lane] = beat;
                return lane;
            }
        }

        return null;
    }

    /// <summary>A double's second lane: opposite, else a quarter turn either way, never a diagonal.</summary>
    private int? PartnerLane(int first, double beat)
    {
        foreach (var steps in new[] { 4, 2, -2 })
        {
            var lane = Lanes.Offset(first, steps);
            if (!Lanes.IsDiagonal(lane) && beat - _laneLastBeat[lane] >= 1d)
            {
                _laneLastBeat[lane] = beat;
                return lane;
            }
        }

        return null;
    }

    private int PickType(IReadOnlyList<float> weights) =>
        weights.Count <= 1 ? 0 : EnemyPicker.Pick(weights, _random.NextDouble());

    private int PickIndex(int[] weights)
    {
        var total = 0;
        foreach (var weight in weights)
        {
            total += weight;
        }

        var roll = _random.Next(total);
        for (var index = 0; index < weights.Length; index++)
        {
            roll -= weights[index];
            if (roll < 0)
            {
                return index;
            }
        }

        return weights.Length - 1;
    }
}
