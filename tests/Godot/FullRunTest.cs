using System;
using System.Linq;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Tests;

/// <summary>
/// A whole Endless run with the real config and a perfect-timing bot: waves 1 to 8 (skipped on a timer), the Warden on
/// wave 5, the tempo change to 140 BPM on wave 7. Every arrival must sit on the beat grid and no life may be lost.
/// </summary>
public partial class FullRunTest : Node
{
    private const double SecondsPerWave = 9d;
    private const int LastWave = 8;
    private const double TimeoutSeconds = 180d;

    private Node _game = null!;
    private EnemySpawner _spawner = null!;
    private RhythmConductor _conductor = null!;
    private DifficultyDirector _director = null!;
    private RunState _run = null!;
    private double _untilSkip = SecondsPerWave;
    private double _elapsed;
    private bool _wardenSeen;
    private bool _wardenDown;
    private int _offGrid;
    private int _checked;
    private int _contacts;
    private bool _done;

    public override void _Ready()
    {
        GetNode<GameState>("/root/GameState").Setup = RunSetup.Default;
        _game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        _spawner = _game.GetNode<EnemySpawner>("EnemySpawner");
        _spawner.Seed = 77;
        AddChild(_game);
        _conductor = _game.GetNode<RhythmConductor>("Conductor");
        _director = _game.GetNode<DifficultyDirector>("DifficultyDirector");
        _run = GetNode<GameState>("/root/GameState").CurrentRun;
        _spawner.EnemySpawned += OnSpawned;
        _spawner.EnemyDefeated += enemy => _wardenDown |= enemy.Definition.IsBoss;
        _spawner.EnemyContacted += _ => _contacts++;
    }

    public override void _Process(double delta)
    {
        if (_done)
        {
            return;
        }

        _elapsed += delta;
        foreach (var enemy in _spawner.ActiveEnemies.ToArray())
        {
            if (enemy.IsActive && !enemy.IsDecoy && _conductor.Now >= enemy.ArrivalTime - 0.01)
            {
                Strike(enemy);
            }
        }

        // Skip ahead, but never while the Warden is still to come or still standing on its wave.
        var wardenPending = _director.IsWardenWave(_director.CurrentWave) && !_wardenDown;
        if ((_untilSkip -= delta) <= 0d && _director.CurrentWave < LastWave && !wardenPending)
        {
            _untilSkip = SecondsPerWave;
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = false });
        }

        if (_director.CurrentWave >= LastWave && _conductor.Clock.Bpm > 139d && _checked > 40)
        {
            Finish();
        }
        else if (_elapsed > TimeoutSeconds || _run.IsGameOver)
        {
            Fail($"Run stalled: wave {_director.CurrentWave}, {_conductor.Clock.Bpm} BPM, lives {_run.Lives}, {_checked} spawns checked.");
        }
    }

    private void Strike(EnemyController enemy)
    {
        var judgment = RhythmKit.Strike(_game, enemy);
        if (judgment != Judgment.Perfect)
        {
            Fail($"An on-beat strike on a {enemy.Definition.EnemyName} was {judgment}.");
        }
    }

    private void OnSpawned(EnemyController enemy)
    {
        _wardenSeen |= enemy.Definition.IsBoss;
        _checked++;
        var halfBeats = enemy.ArrivalBeat * 2d;
        if (Math.Abs(halfBeats - Math.Round(halfBeats)) > 1e-6 ||
            Math.Abs(enemy.ArrivalTime - _conductor.Clock.TimeOf(enemy.ArrivalBeat)) > 1e-6)
        {
            _offGrid++;
        }
    }

    private void Finish()
    {
        RhythmKit.Check(_offGrid == 0, $"{_offGrid} of {_checked} arrivals left the beat grid.");
        RhythmKit.Check(_wardenSeen && _wardenDown, "The Warden must appear on wave 5 and fall.");
        // Score earns extra lives, so count the enemies that reached the hero instead.
        RhythmKit.Check(_contacts == 0 && _run.Lives >= RunState.StartingLives, $"A perfect bot was hit {_contacts} times.");
        RhythmKit.Check(_run.Kills > 40 && _run.Perfects == _run.CorrectInputs, $"Too few kills ({_run.Kills}).");
        _done = true;
        GD.Print($"PASS: full run to wave {_director.CurrentWave} at {_conductor.Clock.Bpm} BPM, {_run.Kills} kills, " +
                 $"{_checked} arrivals on the grid, Warden down, score {_run.Score:N0}.");
        GetNode<GameState>("/root/GameState").Quit();
    }

    private void Fail(string reason)
    {
        if (_done)
        {
            return;
        }

        _done = true;
        GD.PushError(reason);
        GetNode<GameState>("/root/GameState").Quit(1);
    }
}
