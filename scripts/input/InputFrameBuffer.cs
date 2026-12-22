using System;
using System.Collections.Generic;
using RoninRumble.Combos;

namespace RoninRumble.Inputs;

/// <summary>
/// Turns key changes into input frames, one per press or release, emitted the instant they happen. Nothing waits to
/// batch a chord: <see cref="ComboMatcher"/> times chords itself across frames, so a fast player never feels input lag
/// and a key typed straight after a finishing key always reaches the next enemy.
/// </summary>
public sealed class InputFrameBuffer
{
    public const double BufferSeconds = 0.100;

    private readonly Queue<InputFrame> _readyFrames = new();
    private uint _downMask;

    public event Action<InputFrame>? FrameEmitted;

    public int DroppedCount { get; private set; }

    public void SetKeyState(GameKey key, bool isDown, double timestamp)
    {
        var keyMask = GetKeyMask(key);
        if (isDown == ((_downMask & keyMask) != 0))
        {
            return; // A repeat down of a held key, or a release of a key never pressed.
        }

        if (isDown)
        {
            _downMask |= keyMask;
            Enqueue(new InputFrame(new[] { key }, Array.Empty<GameKey>(), timestamp));
            return;
        }

        _downMask &= ~keyMask;
        Enqueue(new InputFrame(Array.Empty<GameKey>(), new[] { key }, timestamp));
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
