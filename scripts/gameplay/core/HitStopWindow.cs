using System;

namespace PulseRonin.Gameplay.Core;

public sealed class HitStopWindow
{
    private const ulong BaseUsec = 40_000;
    private const ulong PerExtraGlyphUsec = 4_000;
    private const ulong MaximumUsec = 80_000;
    private double? _previousScale;
    private ulong _deadline;
    private ulong _limit;

    public bool Active => _previousScale.HasValue;

    public void Start(ulong now, int glyphs, double currentScale)
    {
        if (_previousScale is null)
        {
            _previousScale = currentScale;
            _limit = now + MaximumUsec;
        }

        var duration = BaseUsec + (ulong)Math.Max(0, glyphs - 1) * PerExtraGlyphUsec;
        _deadline = Math.Min(_limit, Math.Max(_deadline, now + duration));
    }

    public double? Expire(ulong now) => now >= _deadline ? Cancel() : null;

    public double? Cancel()
    {
        var scale = _previousScale;
        _previousScale = null;
        _deadline = 0;
        return scale;
    }
}