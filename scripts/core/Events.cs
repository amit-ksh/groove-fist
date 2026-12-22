using System;
using Godot;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Core;

public partial class Events : Node
{
    public event Action<RunState>? RunStateChanged;
    public event Action<int>? StreakMilestoneReached;
    public event Action<RunState>? GameOver;

    public void PublishRunStateChanged(RunState runState)
    {
        ArgumentNullException.ThrowIfNull(runState);
        RunStateChanged?.Invoke(runState);
        if (runState.IsGameOver)
        {
            GameOver?.Invoke(runState);
        }
    }

    public void PublishStreakMilestone(int streak) => StreakMilestoneReached?.Invoke(streak);
}