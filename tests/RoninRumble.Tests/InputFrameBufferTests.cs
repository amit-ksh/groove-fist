using System.Collections.Generic;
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

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.Tick(InputFrameBuffer.ChordWindowSeconds);
        Assert.Empty(frames);

        buffer.Tick(InputFrameBuffer.ChordWindowSeconds + 0.001);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.Up }, frame.Pressed);
        Assert.Equal(0.0, frame.Timestamp);
    }

    [Fact]
    public void TwoPressesWithinWindowEmitOneFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Right, true, 0.059);
        buffer.Tick(0.061);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.Up, GameKey.Right }, frame.Pressed);
    }

    [Fact]
    public void SecondPressAtWindowBoundaryJoinsTheFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Right, true, InputFrameBuffer.ChordWindowSeconds);
        buffer.Tick(0.061);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.Up, GameKey.Right }, frame.Pressed);
    }

    [Fact]
    public void PressAfterWindowStartsANewFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Right, true, 0.061);
        buffer.Tick(0.122);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new[] { GameKey.Up }, frames[0].Pressed);
        Assert.Equal(new[] { GameKey.Right }, frames[1].Pressed);
    }

    [Fact]
    public void ThirdPressJoinsPendingFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Right, true, 0.02);
        buffer.SetKeyState(GameKey.Down, true, 0.04);
        buffer.Tick(0.061);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.Up, GameKey.Right, GameKey.Down }, frame.Pressed);
    }

    [Fact]
    public void RepeatedPendingKeyFlushesTheCurrentFrameWithoutAddingAnotherPress()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Right, true, 0.02);
        buffer.SetKeyState(GameKey.Up, true, 0.03);
        buffer.Tick(0.081);

        var frame = Assert.Single(frames);
        Assert.Equal(new[] { GameKey.Up, GameKey.Right }, frame.Pressed);
    }

    [Fact]
    public void RepeatedStateChangesAreIgnored()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Up, true, 0.01);
        buffer.Tick(0.061);
        buffer.SetKeyState(GameKey.Up, false, 0.07);
        buffer.SetKeyState(GameKey.Up, false, 0.08);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new[] { GameKey.Up }, frames[0].Pressed);
        Assert.Equal(new[] { GameKey.Up }, frames[1].Released);
    }

    [Fact]
    public void ReleaseFlushesPendingPressBeforeReleaseFrame()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Up, false, 0.02);

        Assert.Equal(2, frames.Count);
        Assert.Equal(new[] { GameKey.Up }, frames[0].Pressed);
        Assert.Equal(0.0, frames[0].Timestamp);
        Assert.Equal(new[] { GameKey.Up }, frames[1].Released);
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
        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.SetKeyState(GameKey.Right, true, 0.061);
        buffer.SetKeyState(GameKey.Right, false, 0.07);

        Assert.True(buffer.TryDequeue(0.12, out var first));
        Assert.Equal(new[] { GameKey.Right }, first.Pressed);
        Assert.True(buffer.TryDequeue(0.12, out var second));
        Assert.Equal(new[] { GameKey.Right }, second.Released);
        Assert.False(buffer.TryDequeue(0.12, out _));
        Assert.Equal(1, buffer.DroppedCount);
    }

    [Fact]
    public void FrameEmittedIsRaisedWhenPendingPressesFlush()
    {
        var buffer = new InputFrameBuffer();
        var emittedCount = 0;
        buffer.FrameEmitted += _ => emittedCount++;

        buffer.SetKeyState(GameKey.Up, true, 0.0);
        buffer.Tick(0.061);

        Assert.Equal(1, emittedCount);
    }

    [Fact]
    public void TwoDirectionsWithinTheWindowStrikeTheDiagonalAtTheFirstPressTime()
    {
        var buffer = new InputFrameBuffer();
        var frames = CaptureFrames(buffer);
        buffer.SetKeyState(GameKey.Up, true, 1.000);
        buffer.SetKeyState(GameKey.Right, true, 1.030);
        buffer.Tick(1.100);

        var frame = Assert.Single(frames);
        Assert.Equal(1, RoninRumble.Gameplay.Core.Lanes.FromKeys(frame.Pressed));
        Assert.Equal(1.000, frame.Timestamp, 6);
    }

    private static List<InputFrame> CaptureFrames(InputFrameBuffer buffer)
    {
        var frames = new List<InputFrame>();
        buffer.FrameEmitted += frames.Add;
        return frames;
    }
}