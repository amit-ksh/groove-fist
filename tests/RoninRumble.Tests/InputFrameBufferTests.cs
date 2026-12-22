using System.Collections.Generic;
using RoninRumble.Combos;
using RoninRumble.Inputs;
using Xunit;

namespace RoninRumble.Tests;

public sealed class InputFrameBufferTests
{
    [Fact]
    public void APressIsEmittedTheMomentItHappens()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.A }, frame.Pressed);
        Assert.Empty(frame.Released);
        Assert.Equal(0.0, frame.Timestamp);
    }

    [Fact]
    public void QuickPressesStaySeparateFramesInOrder()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.01);
        buffer.SetKeyState(GameKey.C, true, 0.02);

        Assert.Equal(3, frames.Count);
        Assert.Equal(new[] { GameKey.A }, frames[0].Pressed);
        Assert.Equal(new[] { GameKey.B }, frames[1].Pressed);
        Assert.Equal(new[] { GameKey.C }, frames[2].Pressed);
        Assert.Equal(0.02, frames[2].Timestamp);
    }

    [Fact]
    public void RepeatedStateChangesAreIgnored()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.A, true, 0.01);
        buffer.SetKeyState(GameKey.A, false, 0.07);
        buffer.SetKeyState(GameKey.A, false, 0.08);
        buffer.SetKeyState(GameKey.B, false, 0.09);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new[] { GameKey.A }, frames[0].Pressed);
        Assert.Equal(new[] { GameKey.A }, frames[1].Released);
        Assert.Equal(0.07, frames[1].Timestamp);
        Assert.False(buffer.IsDown(GameKey.A));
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
    public void ChordPressesInSeparateFramesCompleteTheChord()
    {
        var matcher = Matcher(new Chord(new[] { GameKey.A, GameKey.B }));
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.02);

        Assert.Equal(MatchResult.Progress, matcher.Feed(frames[0]));
        Assert.Equal(MatchResult.Completed, matcher.Feed(frames[1]));
    }

    [Fact]
    public void AKeyTypedRightAfterTheFinishingKeyIsNotSwallowed()
    {
        // Batching used to put both keys in one frame, and the matcher dropped the rest of a frame once the combo
        // completed, so the next enemy never saw its first key. Separate frames keep every key.
        var first = Matcher(new Tap(GameKey.A));
        var next = Matcher(new Tap(GameKey.B));
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        buffer.SetKeyState(GameKey.B, true, 0.015);

        Assert.Equal(MatchResult.Completed, first.Feed(frames[0]));
        Assert.Equal(MatchResult.Completed, next.Feed(frames[1]));
    }

    [Fact]
    public void HoldPressAndLateReleaseWorkWithTheMatcherTick()
    {
        var matcher = Matcher(new Hold(GameKey.A, 0.5f));
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.A, true, 0.0);
        Assert.Equal(MatchResult.Progress, matcher.Feed(Assert.Single(frames)));
        Assert.Equal(MatchResult.Completed, matcher.Tick(0.5));

        buffer.SetKeyState(GameKey.A, false, 0.7);
        Assert.Equal(MatchResult.None, matcher.Feed(frames[^1]));
    }

    private static ComboMatcher Matcher(ComboElement element) =>
        new(new Combo(new[] { new ComboPhase(new[] { element }) }, ComboModifier.None, false));

    private static List<InputFrame> CaptureFrames(InputFrameBuffer buffer)
    {
        var frames = new List<InputFrame>();
        buffer.FrameEmitted += frames.Add;
        return frames;
    }
}
