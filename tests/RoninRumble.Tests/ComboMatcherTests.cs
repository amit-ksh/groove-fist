using System;
using RoninRumble.Combos;
using RoninRumble.Inputs;
using Xunit;
using ComboType = RoninRumble.Combos.Combo;

namespace RoninRumble.Tests;

public sealed class ComboMatcherTests
{
    [Fact]
    public void TapCompletesOnItsExpectedKey()
    {
        var matcher = CreateMatcher(new Tap(GameKey.A));

        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.0, GameKey.A)));
    }

    [Fact]
    public void WrongTapFailsAndLeavesTheMatcherReadyToRetry()
    {
        var matcher = CreateMatcher(new Tap(GameKey.A));

        Assert.Equal(MatchResult.Failed, matcher.Feed(Frame(1.0, GameKey.B)));
        Assert.Equal(0, matcher.ElementIndex);
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.1, GameKey.A)));
    }

    [Fact]
    public void SequenceCompletesWhenKeysArriveInOrder()
    {
        var matcher = CreateMatcher(new Tap(GameKey.A), new Tap(GameKey.B));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(1.0, GameKey.A)));
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.1, GameKey.B)));
    }

    [Fact]
    public void WrongSequenceKeyResetsTheCurrentPhaseForRetry()
    {
        var matcher = CreateMatcher(new Tap(GameKey.A), new Tap(GameKey.B));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(1.0, GameKey.A)));
        Assert.Equal(MatchResult.Failed, matcher.Feed(Frame(1.1, GameKey.C)));
        Assert.Equal(0, matcher.ElementIndex);
        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(1.2, GameKey.A)));
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.3, GameKey.B)));
    }

    [Fact]
    public void SequenceCanBeFedAsOneFrame()
    {
        var matcher = CreateMatcher(new Tap(GameKey.A), new Tap(GameKey.B));

        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.0, GameKey.A, GameKey.B)));
    }

    [Fact]
    public void ChordCompletesWhenAllKeysArriveInOneFrame()
    {
        var matcher = CreateMatcher(new Chord(new[] { GameKey.A, GameKey.B }));

        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.0, GameKey.A, GameKey.B)));
    }

    [Fact]
    public void ChordCompletesWhenKeysArriveAcrossFramesWithinWindow()
    {
        var matcher = CreateMatcher(new Chord(new[] { GameKey.A, GameKey.B }));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(0.0, GameKey.A)));
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(0.06, GameKey.B)));
    }

    [Fact]
    public void ChordAcceptsSecondKeyAtExactWindowBoundary()
    {
        var matcher = CreateMatcher(new Chord(new[] { GameKey.A, GameKey.B }));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(0.0, GameKey.A)));
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(ComboMatcher.ChordWindowSeconds, GameKey.B)));
    }

    [Fact]
    public void ChordFailsWhenSecondKeyArrivesOutsideWindow()
    {
        var matcher = CreateMatcher(new Chord(new[] { GameKey.A, GameKey.B }));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(0.0, GameKey.A)));
        Assert.Equal(MatchResult.Failed, matcher.Feed(Frame(0.061, GameKey.B)));
    }

    [Fact]
    public void TickFailsAnIncompleteChordAfterWindowExpires()
    {
        var matcher = CreateMatcher(new Chord(new[] { GameKey.A, GameKey.B }));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(0.0, GameKey.A)));
        Assert.Equal(MatchResult.Failed, matcher.Tick(0.061));
    }

    [Fact]
    public void UnexpectedKeyFailsChord()
    {
        var matcher = CreateMatcher(new Chord(new[] { GameKey.A, GameKey.B }));

        Assert.Equal(MatchResult.Failed, matcher.Feed(Frame(1.0, GameKey.C)));
    }

    [Fact]
    public void HoldCompletesAfterRequiredDuration()
    {
        var matcher = CreateMatcher(new Hold(GameKey.A, 0.6f));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(2.0, GameKey.A)));
        Assert.Equal(MatchResult.Completed, matcher.Tick(2.61));
    }

    [Fact]
    public void IsHoldingTracksTheActiveHold()
    {
        var matcher = CreateMatcher(new Hold(GameKey.A, 0.6f), new Tap(GameKey.B));

        Assert.False(matcher.IsHolding);
        matcher.Feed(Frame(2.0, GameKey.A));
        Assert.True(matcher.IsHolding);
        Assert.Equal(0.6, matcher.CurrentHoldSeconds, 6);
        matcher.Tick(2.61);
        Assert.False(matcher.IsHolding);
    }

    [Fact]
    public void HoldFailsWhenReleasedEarly()
    {
        var matcher = CreateMatcher(new Hold(GameKey.A, 0.6f));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(2.0, GameKey.A)));
        Assert.Equal(MatchResult.Failed, matcher.Feed(FrameWithRelease(2.2, GameKey.A)));
    }

    [Fact]
    public void HoldDoesNotCompleteBeforeRequiredDuration()
    {
        var matcher = CreateMatcher(new Hold(GameKey.A, 0.6f));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(2.0, GameKey.A)));
        Assert.Equal(MatchResult.None, matcher.Tick(2.5));
        Assert.Equal(0, matcher.ElementIndex);
    }

    [Fact]
    public void UnexpectedPressDuringHoldFails()
    {
        var matcher = CreateMatcher(new Hold(GameKey.A, 0.6f));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(2.0, GameKey.A)));
        Assert.Equal(MatchResult.Failed, matcher.Feed(Frame(2.1, GameKey.B)));
    }

    [Fact]
    public void MashCountsCorrectPressesAndCompletesAtRequiredCount()
    {
        var matcher = CreateMatcher(new Mash(GameKey.A, 3));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(1.0, GameKey.A)));
        Assert.Equal(1, matcher.MashCount);
        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(1.1, GameKey.A)));
        Assert.Equal(2, matcher.MashCount);
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.2, GameKey.A)));
    }

    [Fact]
    public void WrongMashKeyFails()
    {
        var matcher = CreateMatcher(new Mash(GameKey.A, 3));

        Assert.Equal(MatchResult.Failed, matcher.Feed(Frame(1.0, GameKey.B)));
        Assert.Equal(0, matcher.MashCount);
    }

    [Fact]
    public void ReverseModifierMatchesKeysInReverseOrder()
    {
        var matcher = CreateMatcher(ComboModifier.Reverse, new Tap(GameKey.A), new Tap(GameKey.B));

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(1.0, GameKey.B)));
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.1, GameKey.A)));
    }

    [Fact]
    public void MirrorModifierMatchesSwappedDirectionAndActionKeys()
    {
        var matcher = CreateMatcher(
            ComboModifier.Mirror,
            new Tap(GameKey.Left),
            new Tap(GameKey.A),
            new Tap(GameKey.B),
            new Tap(GameKey.Up));

        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.0, GameKey.Right, GameKey.D, GameKey.C, GameKey.Up)));
    }

    [Fact]
    public void ReverseAndMirrorModifiersCanBeCombined()
    {
        var matcher = CreateMatcher(
            ComboModifier.Reverse | ComboModifier.Mirror,
            new Tap(GameKey.A),
            new Tap(GameKey.Left),
            new Tap(GameKey.Down));

        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.0, GameKey.Down, GameKey.Right, GameKey.D)));
    }

    [Fact]
    public void CompletingOnePhaseReportsPhaseCompletedBeforeFinalCompletion()
    {
        var combo = new ComboType(
            new[]
            {
                new ComboPhase(new ComboElement[] { new Tap(GameKey.A) }),
                new ComboPhase(new ComboElement[] { new Tap(GameKey.B) })
            },
            ComboModifier.None,
            false);
        var matcher = new ComboMatcher(combo);

        Assert.Equal(MatchResult.PhaseCompleted, matcher.Feed(Frame(1.0, GameKey.A)));
        Assert.Equal(1, matcher.CurrentPhaseIndex);
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.1, GameKey.B)));
    }

    [Fact]
    public void PhaseCompletionIsPreservedWhenNextPhaseProgressesInSameFrame()
    {
        var combo = new ComboType(
            new[]
            {
                new ComboPhase(new ComboElement[] { new Tap(GameKey.A) }),
                new ComboPhase(new ComboElement[] { new Tap(GameKey.B), new Tap(GameKey.C) })
            },
            ComboModifier.None,
            false);
        var matcher = new ComboMatcher(combo);

        Assert.Equal(MatchResult.PhaseCompleted, matcher.Feed(Frame(1.0, GameKey.A, GameKey.B)));
        Assert.Equal(1, matcher.CurrentPhaseIndex);
        Assert.Equal(1, matcher.ElementIndex);
    }

    [Fact]
    public void TickPhaseCompletionIsPreservedWhenNextPhaseProgressesInSameFrame()
    {
        var combo = new ComboType(
            new[]
            {
                new ComboPhase(new ComboElement[] { new Hold(GameKey.A, 0.5f) }),
                new ComboPhase(new ComboElement[] { new Tap(GameKey.B), new Tap(GameKey.C) })
            },
            ComboModifier.None,
            false);
        var matcher = new ComboMatcher(combo);

        Assert.Equal(MatchResult.Progress, matcher.Feed(Frame(0.0, GameKey.A)));
        Assert.Equal(MatchResult.PhaseCompleted, matcher.Feed(Frame(0.5, GameKey.B)));
        Assert.Equal(1, matcher.CurrentPhaseIndex);
        Assert.Equal(1, matcher.ElementIndex);
    }

    [Fact]
    public void ReleasesAreIgnoredOutsideHoldElements()
    {
        var matcher = CreateMatcher(new Tap(GameKey.A));

        Assert.Equal(MatchResult.None, matcher.Feed(FrameWithRelease(1.0, GameKey.B)));
        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.1, GameKey.A)));
    }

    [Fact]
    public void InputAfterCompletionIsIgnored()
    {
        var matcher = CreateMatcher(new Tap(GameKey.A));

        Assert.Equal(MatchResult.Completed, matcher.Feed(Frame(1.0, GameKey.A)));
        Assert.Equal(MatchResult.None, matcher.Feed(Frame(1.1, GameKey.B)));
        Assert.Equal(MatchResult.None, matcher.Tick(2.0));
    }

    private static ComboMatcher CreateMatcher(params ComboElement[] elements) => CreateMatcher(ComboModifier.None, elements);

    private static ComboMatcher CreateMatcher(ComboModifier modifier, params ComboElement[] elements)
    {
        var combo = new ComboType(new[] { new ComboPhase(elements) }, modifier, false);
        return new ComboMatcher(combo);
    }

    private static InputFrame Frame(double timestamp, params GameKey[] pressed) =>
        new(pressed, Array.Empty<GameKey>(), timestamp);

    private static InputFrame FrameWithRelease(double timestamp, params GameKey[] released) =>
        new(Array.Empty<GameKey>(), released, timestamp);
}