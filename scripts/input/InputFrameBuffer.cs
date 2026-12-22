using System;
using System.Collections.Generic;

namespace RoninRumble.Inputs;

public sealed class InputFrameBuffer
{
    /// <summary>GDD 4.2: two directions within this window strike the diagonal between them.</summary>
    public const double ChordWindowSeconds = 0.060;
    public const double BufferSeconds = 0.100;

    private readonly Queue<InputFrame> _readyFrames = new();
    private readonly List<GameKey> _pendingPresses = new();
    private uint _downMask;
    private double _pendingTimestamp;

    public event Action<InputFrame>? FrameEmitted;

    public int DroppedCount { get; private set; }

    public void SetKeyState(GameKey key, bool isDown, double timestamp)
    {
        var keyMask = GetKeyMask(key);
        if (isDown)
        {
            if ((_downMask & keyMask) != 0)
            {
                FlushPendingPresses();
                return;
            }

            _downMask |= keyMask;
            AddPress(key, timestamp);
            return;
        }

        if ((_downMask & keyMask) == 0)
        {
            return;
        }

        FlushPendingPresses();
        _downMask &= ~keyMask;
        Enqueue(new InputFrame(Array.Empty<GameKey>(), new[] { key }, timestamp));
    }

    public void Tick(double now)
    {
        if (_pendingPresses.Count > 0 && now - _pendingTimestamp > ChordWindowSeconds)
        {
            FlushPendingPresses();
        }
    }

    public bool TryDequeue(double now, out InputFrame frame)
    {
        while (_readyFrames.Count > 0 && now - _readyFrames.Peek().Timestamp > BufferSeconds)
        {
            _readyFrames.Dequeue();
            DroppedCount++;
        }

        if (_readyFrames.Count == 0)
        {
            frame = default;
            return false;
        }

        frame = _readyFrames.Dequeue();
        return true;
    }

    public bool IsDown(GameKey key) => (_downMask & GetKeyMask(key)) != 0;

    private void AddPress(GameKey key, double timestamp)
    {
        if (_pendingPresses.Count > 0 && timestamp - _pendingTimestamp > ChordWindowSeconds)
        {
            FlushPendingPresses();
        }

        if (_pendingPresses.Count == 0)
        {
            _pendingTimestamp = timestamp;
        }

        _pendingPresses.Add(key);
    }

    private void FlushPendingPresses()
    {
        if (_pendingPresses.Count == 0)
        {
            return;
        }

        var pressed = _pendingPresses.ToArray();
        _pendingPresses.Clear();
        Enqueue(new InputFrame(pressed, Array.Empty<GameKey>(), _pendingTimestamp));
    }

    private void Enqueue(InputFrame frame)
    {
        _readyFrames.Enqueue(frame);
        FrameEmitted?.Invoke(frame);
    }

    private static uint GetKeyMask(GameKey key)
    {
        if ((uint)key >= 32)
        {
            throw new ArgumentOutOfRangeException(nameof(key), key, "Game key is outside the supported range.");
        }

        return 1u << (int)key;
    }
}