using System.Collections.Generic;

namespace RoninRumble.Gameplay.Core;

/// <summary>GDD 8.3 dynamic assist: two lives lost within 20 s make the next three enemies one budget cheaper.</summary>
public sealed class AssistTracker
{
    public const double WindowSeconds = 20d;
    public const int EasedSpawns = 3;

    private readonly Queue<double> _losses = new();
    private int _easedLeft;

    public void RecordLifeLost(double seconds)
    {
        _losses.Enqueue(seconds);
        while (_losses.Count > 0 && seconds - _losses.Peek() > WindowSeconds)
        {
            _losses.Dequeue();
        }

        if (_losses.Count >= 2)
        {
            _losses.Clear();
            _easedLeft = EasedSpawns;
        }
    }

    /// <summary>Budget to subtract from the next spawn (1 while easing, else 0).</summary>
    public int NextBudgetReduction()
    {
        if (_easedLeft == 0)
        {
            return 0;
        }

        _easedLeft--;
        return 1;
    }
}
