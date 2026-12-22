using Godot;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Core;

public partial class GameState : Node
{
    public RunState CurrentRun { get; private set; } = new();
    public long Seed { get; private set; }
    public bool IsPaused { get; set; }

    /// <summary>Chosen by the menu (or Retry) before Game.tscn loads; read by the run's systems on start.</summary>
    public RunSetup Setup { get; set; } = RunSetup.Default;

    private const ulong AudioReleaseMsec = 150;

    public override void _Ready() => GetTree().AutoAcceptQuit = false;

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Quit();
        }
    }

    /// <summary>
    /// Stops every sound, then quits once the audio server has released the playbacks.
    /// Quitting while audio plays leaks the playback objects in Godot 4.3.
    /// </summary>
    public async void Quit(int exitCode = 0)
    {
        // Freeze gameplay so nothing starts a new sound while the old ones are released.
        GetTree().Paused = true;
        foreach (var node in GetTree().Root.FindChildren("*", nameof(AudioStreamPlayer), true, false))
        {
            ((AudioStreamPlayer)node).Stop();
        }

        var releaseAt = Time.GetTicksMsec() + AudioReleaseMsec;
        while (Time.GetTicksMsec() < releaseAt)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        GetTree().Quit(exitCode);
    }

    public RunState BeginRun(long seed)
    {
        Seed = seed;
        IsPaused = false;
        CurrentRun = new RunState(Setup.StartTier);
        return CurrentRun;
    }
}