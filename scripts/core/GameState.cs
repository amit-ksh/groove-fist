using System;
using System.Linq;
using Godot;
using GrooveFist.Gameplay.Core;

namespace GrooveFist.Core;

public partial class GameState : Node
{
    public RunState CurrentRun { get; private set; } = new();
    public long Seed { get; private set; }
    public bool IsPaused { get; set; }

    /// <summary>Chosen by the menu (or Retry) before Game.tscn loads; read by the run's systems on start.</summary>
    public RunSetup Setup { get; set; } = RunSetup.Default;

    /// <summary>Who saved a score this session; their next saves skip the "already exists" confirmation. Never stored.</summary>
    public string? SessionPlayer { get; set; }

    private const ulong AudioReleaseMsec = 150;

    // A C#-scripted resource whose sub-resources are also C# scripts (DifficultyConfig and its stages) must outlive
    // every C# reference to it. If the GC finalises such a graph in one collection, Godot 4.3 frees the children
    // natively before their own finalisers run and aborts with "gchandle.is_released()". Only that graph is pinned:
    // EnemyDefinition has no scripted children, and keeping its model scenes resident crashed release builds on exit.
    private static readonly string[] PinnedResources = { "res://data/difficulty_config.tres" };

    private readonly System.Collections.Generic.List<Resource> _pinned = new();

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        CopyLegacyUserFiles();
        foreach (var path in PinnedResources)
        {
            _pinned.Add(GD.Load<Resource>(path));
        }
    }

    /// <summary>
    /// config/name names the user:// folder, and the game was called PulseRonin until v1.1 and Ronin Rumble until
    /// v1.2. Copies the newest old folder's save and settings once, before SaveSystem and Settings (later autoloads)
    /// read them. Never overwrites.
    /// </summary>
    private static void CopyLegacyUserFiles()
    {
        var current = OS.GetUserDataDir();
        var parent = System.IO.Path.GetDirectoryName(current) ?? current;
        foreach (var file in new[] { "save.json", "settings.json" })
        {
            var from = new[] { "Ronin Rumble", "PulseRonin" }.Select(name => System.IO.Path.Combine(parent, name, file))
                .FirstOrDefault(System.IO.File.Exists);
            if (from is null)
            {
                continue;
            }

            var to = System.IO.Path.Combine(current, file);
            try
            {
                if (!System.IO.File.Exists(to))
                {
                    System.IO.Directory.CreateDirectory(current);
                    System.IO.File.Copy(from, to);
                }
            }
            catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
            {
                GD.PushWarning($"Could not copy {from}: {error.Message}");
            }
        }
    }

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

        // Godot 4.3's release template intermittently faults (0xC0000005) inside its own teardown once gameplay
        // has run; debug builds of the same code exit cleanly. Every save is already written synchronously, so a
        // release build ends the process here instead. Debug builds keep the normal teardown, so checks still see leaks.
        if (!OS.IsDebugBuild() && OperatingSystem.IsWindows())
        {
            TerminateProcess(GetCurrentProcess(), (uint)exitCode);
        }

        GetTree().Quit(exitCode);
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool TerminateProcess(IntPtr process, uint exitCode);

    /// <summary>
    /// Autoloads leave the tree last, after every scene. Unpin here, while the engine is still running: resources
    /// still referenced from C# when Godot tears its resources down crash Godot 4.3 release builds on exit.
    /// </summary>
    public override void _ExitTree()
    {
        foreach (var resource in _pinned)
        {
            resource.Dispose();
        }

        _pinned.Clear();
    }

    public RunState BeginRun(long seed)
    {
        Seed = seed;
        IsPaused = false;
        CurrentRun = new RunState();
        return CurrentRun;
    }
}