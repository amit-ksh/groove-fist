using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>
/// Real-time hit-stop deadline: 40 ms, plus 4 ms per extra glyph, with overlapping kills extending one window
/// capped at 80 ms from its start. The caller restores the base time scale when it ends.
/// </summary>
public sealed class HitStopWindow
{
    private const ulong BaseUsec = 40_000;
    private const ulong PerExtraGlyphUsec = 4_000;
    private const ulong MaximumUsec = 80_000;
    private ulong _deadline;
    private ulong _limit;

    public bool Active { get; private set; }

    public void Start(ulong now, int glyphs)
    {
        if (!Active)
        {
            Active = true;
            _limit = now + MaximumUsec;
        }

        var duration = BaseUsec + (ulong)Math.Max(0, glyphs - 1) * PerExtraGlyphUsec;
        _deadline = Math.Min(_limit, Math.Max(_deadline, now + duration));
    }

    /// <summary>Returns true on the call that ends the window.</summary>
    public bool Expire(ulong now) => Active && now >= _deadline && Cancel();

    /// <summary>Ends the window early (pause, Game Over). Returns true if it was running.</summary>
    public bool Cancel()
    {
        var wasActive = Active;
        Active = false;
        _deadline = 0;
        return wasActive;
    }
}
