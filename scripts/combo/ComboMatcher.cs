using System;
using System.Collections.Generic;
using RoninRumble.Inputs;

namespace RoninRumble.Combos;

public sealed class ComboMatcher
{
    public const double ChordWindowSeconds = 0.060;

    private readonly IReadOnlyList<ComboPhase> _phases;
    private bool _isCompleted;
    private bool _chordInProgress;
    private int _chordExpectedMask;
    private int _chordPressedMask;
    private double _chordStartedAt;
    private bool _holdInProgress;
    private double _holdStartedAt;

    public ComboMatcher(Combo combo)
    {
        ArgumentNullException.ThrowIfNull(combo);
        _phases = combo.ExpectedInputs();
    }

    public int CurrentPhaseIndex { get; private set; }
    public int ElementIndex { get; private set; }
    public int MashCount { get; private set; }
    public bool IsHolding => _holdInProgress;
    public double CurrentHoldSeconds => _holdInProgress && GetCurrentElement() is Hold hold ? hold.Seconds : 0d;

    public MatchResult Feed(InputFrame frame)
    {
        if (_isCompleted)
        {
            return MatchResult.None;
        }

        var result = Tick(frame.Timestamp);
        if (result is MatchResult.Failed or MatchResult.Completed)
        {
            return result;
        }

        for (var index = 0; index < frame.Pressed.Count; index++)
        {
            var pressResult = ProcessPress(frame.Pressed[index], frame.Timestamp);
            if (pressResult is MatchResult.Failed or MatchResult.Completed)
            {
                return pressResult;
            }

            result = StrongestResult(result, pressResult);
        }

        for (var index = 0; index < frame.Released.Count; index++)
        {
            if (_holdInProgress && GetCurrentElement() is Hold hold && frame.Released[index] == hold.Key)
            {
                return Fail();
            }
        }

        return result;
    }

    public MatchResult Tick(double now)
    {
        if (_isCompleted)
        {
            return MatchResult.None;
        }

        if (_chordInProgress && now - _chordStartedAt > ChordWindowSeconds)
        {
            return Fail();
        }

        if (_holdInProgress && GetCurrentElement() is Hold hold && now - _holdStartedAt >= hold.Seconds)
        {
            return AdvanceElement();
        }

        return MatchResult.None;
    }

    private MatchResult ProcessPress(GameKey key, double timestamp)
    {
        return GetCurrentElement() switch
        {
            Tap tap => key == tap.Key ? AdvanceElement() : Fail(),
            Chord chord => ProcessChordPress(chord, key, timestamp),
            Hold hold => ProcessHoldPress(hold, key, timestamp),
            Mash mash => ProcessMashPress(mash, key),
            _ => throw new NotSupportedException($"Unsupported combo element type: {GetCurrentElement().GetType().Name}.")
        };
    }

    private MatchResult ProcessChordPress(Chord chord, GameKey key, double timestamp)
    {
        var keyMask = GetKeyMask(key);
        if (!_chordInProgress)
        {
            var expectedMask = GetChordMask(chord);
            if ((expectedMask & keyMask) == 0)
            {
                return Fail();
            }

            _chordExpectedMask = expectedMask;
            _chordPressedMask = 0;
            _chordStartedAt = timestamp;
            _chordInProgress = true;
        }
        else if (timestamp - _chordStartedAt > ChordWindowSeconds)
        {
            return Fail();
        }

        if ((_chordExpectedMask & keyMask) == 0)
        {
            return Fail();
        }

        _chordPressedMask |= keyMask;
        return _chordPressedMask == _chordExpectedMask ? AdvanceElement() : MatchResult.Progress;
    }

    private MatchResult ProcessHoldPress(Hold hold, GameKey key, double timestamp)
    {
        if (key != hold.Key || _holdInProgress)
        {
            return Fail();
        }

        _holdInProgress = true;
        _holdStartedAt = timestamp;
        return MatchResult.Progress;
    }

    private MatchResult ProcessMashPress(Mash mash, GameKey key)
    {
        if (key != mash.Key)
        {
            return Fail();
        }

        MashCount++;
        return MashCount >= mash.Count ? AdvanceElement() : MatchResult.Progress;
    }

    private MatchResult AdvanceElement()
    {
        ResetElementState();
        ElementIndex++;
        if (ElementIndex < _phases[CurrentPhaseIndex].Elements.Count)
        {
            return MatchResult.Progress;
        }

        CurrentPhaseIndex++;
        ElementIndex = 0;
        if (CurrentPhaseIndex == _phases.Count)
        {
            _isCompleted = true;
            return MatchResult.Completed;
        }

        return MatchResult.PhaseCompleted;
    }

    private MatchResult Fail()
    {
        ElementIndex = 0;
        ResetElementState();
        return MatchResult.Failed;
    }

    private void ResetElementState()
    {
        MashCount = 0;
        _chordInProgress = false;
        _chordExpectedMask = 0;
        _chordPressedMask = 0;
        _holdInProgress = false;
    }

    private ComboElement GetCurrentElement() => _phases[CurrentPhaseIndex].Elements[ElementIndex];

    private static int GetChordMask(Chord chord)
    {
        var mask = 0;
        for (var index = 0; index < chord.Keys.Count; index++)
        {
            mask |= GetKeyMask(chord.Keys[index]);
        }

        return mask;
    }

    private static MatchResult StrongestResult(MatchResult current, MatchResult candidate) =>
        GetResultPriority(candidate) > GetResultPriority(current) ? candidate : current;

    private static int GetResultPriority(MatchResult result) => result switch
    {
        MatchResult.Completed => 4,
        MatchResult.Failed => 3,
        MatchResult.PhaseCompleted => 2,
        MatchResult.Progress => 1,
        _ => 0
    };

    private static int GetKeyMask(GameKey key)
    {
        var keyIndex = (int)key;
        if (keyIndex < 0 || keyIndex > (int)GameKey.D)
        {
            throw new ArgumentOutOfRangeException(nameof(key));
        }

        return 1 << keyIndex;
    }
}