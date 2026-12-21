using Godot;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Core;

public partial class GameState : Node
{
    public RunState CurrentRun { get; private set; } = new();
    public long Seed { get; private set; }
    public bool IsPaused { get; set; }

    public RunState BeginRun(long seed)
    {
        Seed = seed;
        IsPaused = false;
        CurrentRun = new RunState();
        return CurrentRun;
    }
}