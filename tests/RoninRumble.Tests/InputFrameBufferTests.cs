using System.Collections.Generic;
using RoninRumble.Combos;
using RoninRumble.Inputs;
using Xunit;

namespace RoninRumble.Tests;

public sealed class InputFrameBufferTests
{
    [Fact]
    public void SinglePressEmitsOnlyAfterChordWindowPasses()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.Tick(InputFrameBuffer.ChordWindowSeconds);
        Assert.Empty(frames);

        buffer.Tick(InputFrameBuffer.ChordWindowSeconds + 0.001);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.A }, frame.Pressed);
        Assert.Equal(0.0, frame.Timestamp);
    }

    [Fact]
    public void TwoPressesWithinWindowEmitOneFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.059);
        buffer.Tick(0.061);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.A, GameKey.B }, frame.Pressed);
    }

    [Fact]
    public void SecondPressAtWindowBoundaryJoinsTheFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, InputFrameBuffer.ChordWindowSeconds);
        buffer.Tick(0.061);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.A, GameKey.B }, frame.Pressed);
    }

    [Fact]
    public void PressAfterWindowStartsANewFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.061);
        buffer.Tick(0.122);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new[] { GameKey.A }, frames[0].Pressed);
        Assert.Equal(new[] { GameKey.B }, frames[1].Pressed);
    }

    [Fact]
    public void ThirdPressJoinsPendingFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.02);
        buffer.SetKeyState(GameKey.C, true, 0.04);
        buffer.Tick(0.061);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.A, GameKey.B, GameKey.C }, frame.Pressed);
    }

    [Fact]
    public void RepeatedPendingKeyFlushesTheCurrentFrameWithoutAddingAnotherPress()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.02);
        buffer.SetKeyState(GameKey.A, true, 0.03);
        buffer.Tick(0.081);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.A, GameKey.B }, frame.Pressed);
    }

    [Fact]
    public void RepeatedStateChangesAreIgnored()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.A, true, 0.01);
        buffer.Tick(0.061);
        buffer.SetKeyState(GameKey.A, false, 0.07);
        buffer.SetKeyState(GameKey.A, false, 0.08);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new[] { GameKey.A }, frames[0].Pressed);
        Assert.Equal(new[] { GameKey.A }, frames[1].Released);
    }

    [Fact]
    public void ReleaseFlushesPendingPressBeforeReleaseFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.A, false, 0.02);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new[] { GameKey.A }, frames[0].Pressed);
        Assert.Equal(0.0, frames[0].Timestamp);
        Assert.Equal(new[] { GameKey.A }, frames[1].Released);
        Assert.Equal(0.02, frames[1].Timestamp);
    }

    [Fact]
    public void TickWithNoPendingPressEmitsNothing()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.Tick(10.0);

        Assert.Empty(frames);
    }

    [Fact]
    public void TryDequeueDropsExpiredFramesAndPreservesTheOrderOfFreshFrames()
    {
        var buffer = new InputFrameBuffer();
        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.061);
        buffer.SetKeyState(GameKey.B, false, 0.07);

        Assert.True(buffer.TryDequeue(0.12, out var first));
        Assert.Equal(new[] { GameKey.B }, first.Pressed);
        Assert.True(buffer.TryDequeue(0.12, out var second));
        Assert.Equal(new[] { GameKey.B }, second.Released);
        Assert.False(buffer.TryDequeue(0.12, out _));
        Assert.Equal(1, buffer.DroppedCount);
    }

    [Fact]
    public void FrameEmittedIsRaisedWhenPendingPressesFlush()
    {
        var buffer = new InputFrameBuffer();
        var emittedCount = 0;
        buffer.FrameEmitted += _ => emittedCount++;

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.Tick(0.061);

        Assert.Equal(1, emittedCount);
    }

    [Fact]
    public void GroupedPressFrameCompletesChordInComboMatcher()
    {
        var combo = new Combo(
            new[] { new ComboPhase(new ComboElement[] { new Chord(new[] { GameKey.A, GameKey.B }) }) },
            ComboModifier.None,
            false);
        var matcher = new ComboMatcher(combo);
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.02);
        buffer.Tick(0.061);

        Assert.Equal(MatchResult.Completed, matcher.Feed(Assert.Single(frames)));
    }

    [Fact]
    public void FastSequenceArrivesAsTwoFramesAndCompletesCombo()
    {
        var combo = new Combo(
            new[] { new ComboPhase(new ComboElement[] { new Tap(GameKey.A), new Tap(GameKey.B) }) },
            ComboModifier.None,
            false);
        var matcher = new ComboMatcher(combo);
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.061);
        buffer.Tick(0.122);

        Assert.Equal(2, frames.Count);
        Assert.Equal(MatchResult.Progress, matcher.Feed(frames[0]));
        Assert.Equal(MatchResult.Completed, matcher.Feed(frames[1]));
    }

    [Fact]
    public void HoldPressFlushesAndMatcherCanTickBeforeLateRelease()
    {
        var combo = new Combo(
            new[] { new ComboPhase(new ComboElement[] { new Hold(GameKey.A, 0.5f) }) },
            ComboModifier.None,
            false);
        var matcher = new ComboMatcher(combo);
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.Tick(0.061);
        Assert.Equal(MatchResult.Progress, matcher.Feed(Assert.Single(frames)));
        Assert.Equal(MatchResult.Completed, matcher.Tick(0.5));

        buffer.SetKeyState(GameKey.A, false, 0.7);
        Assert.True(buffer.TryDequeue(0.7, out var releaseFrame));
        Assert.Equal(MatchResult.None, matcher.Feed(releaseFrame));
    }

    private static List<InputFrame> CaptureFrames(InputFrameBuffer buffer)
    {
        var frames = new List<InputFrame>();
        buffer.FrameEmitted += frames.Add;
        return frames;
    }
}