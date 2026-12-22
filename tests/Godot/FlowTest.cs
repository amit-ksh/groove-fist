using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Tests;

/// <summary>
/// GDD 7 flow: a bot that types every enemy's whole combo through the real input path the moment it appears, several
/// keys in one frame. The game must never be what slows it down: no key is lost, time never freezes, a fallen enemy's
/// replacement walks in on the respawn delay, and the HUD shows run time (there are no waves).
/// </summary>
public partial class FlowTest : Node
{
    private const double RunSeconds = 30d;
    private const double FrameSlack = 2d / 60d;

    private static readonly Dictionary<GameKey, StringName> Actions = new()
    {
        [GameKey.Up] = "dir_up", [GameKey.Down] = "dir_down", [GameKey.Left] = "dir_left", [GameKey.Right] = "dir_right",
        [GameKey.A] = "act_a", [GameKey.B] = "act_b", [GameKey.C] = "act_c", [GameKey.D] = "act_d"
    };

    public override async void _Ready()
    {
        try
        {
            await CheckFlow();
            GD.Print("PASS: instant typing loses no key, no hit-stop, kill-driven respawns, run clock HUD.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CheckFlow()
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 29;
        var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
        AddChild(game);
        var run = GetNode<GameState>("/root/GameState").CurrentRun;
        var clock = game.GetNode<Label>("DebugOverlay/Hud/ClockLabel");
        var typed = new HashSet<int>();
        var emptySince = -1d;
        var longestEmpty = 0d;
        var allowedEmpty = 0d;

        while (director.Elapsed < RunSeconds)
        {
            Check(Engine.TimeScale == 1d, $"Time scale {Engine.TimeScale} at {director.Elapsed:0.00} s: kills must never stop time.");
            foreach (var enemy in spawner.ActiveEnemies.ToArray())
            {
                if (enemy.IsActive && !enemy.IsDecoy && typed.Add(enemy.Id))
                {
                    Type(enemy.Combo);
                }
            }

            if (spawner.ActiveEnemies.Count == 0 && director.Elapsed > 1.5d)
            {
                if (emptySince < 0d)
                {
                    emptySince = director.Elapsed;
                    allowedEmpty = director.CurrentSettings.RespawnDelay + FrameSlack;
                }

                longestEmpty = Math.Max(longestEmpty, director.Elapsed - emptySince);
                Check(director.Elapsed - emptySince <= allowedEmpty,
                    $"The street stayed empty {director.Elapsed - emptySince:0.00} s after the player cleared it.");
            }
            else
            {
                emptySince = -1d;
            }

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        GD.Print($"Flow: {run.Kills} kills in {RunSeconds:0} s, {run.InputAttempts} keys, longest empty street {longestEmpty:0.00} s.");
        Check(run.InputAttempts > 0 && run.CorrectInputs == run.InputAttempts, $"Keys were lost or misread: {run.CorrectInputs}/{run.InputAttempts}.");
        Check(run.Lives == RunState.StartingLives, "An instant player must never be reached.");
        Check(run.Kills >= 35, $"Only {run.Kills} kills: the game held the player back.");
        Check(clock.Text == RunClock.Format(director.Elapsed), $"HUD clock shows '{clock.Text}'.");
        var hudText = game.GetNode("DebugOverlay/Hud").FindChildren("*", nameof(Label), true, false).Cast<Label>().Select(l => l.Text);
        Check(hudText.All(text => !text.Contains("WAVE", StringComparison.Ordinal)), "The HUD still mentions waves.");
        game.QueueFree();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>The whole combo in one frame, as fast as a player could ever go.</summary>
    private static void Type(Combo combo)
    {
        foreach (var phase in combo.ExpectedInputs())
        {
            foreach (var element in phase.Elements)
            {
                var keys = element switch
                {
                    Tap tap => new[] { tap.Key },
                    Chord chord => chord.Keys.ToArray(),
                    Mash mash => Enumerable.Repeat(mash.Key, mash.Count).ToArray(),
                    _ => throw new InvalidOperationException($"The first 30 s should not need {element.GetType().Name}.")
                };
                if (element is Chord)
                {
                    Array.ForEach(keys, key => Send(key, true));
                    Array.ForEach(keys, key => Send(key, false));
                    continue;
                }

                foreach (var key in keys)
                {
                    Send(key, true);
                    Send(key, false);
                }
            }
        }
    }

    private static void Send(GameKey key, bool pressed) =>
        Input.ParseInputEvent(new InputEventAction { Action = Actions[key], Pressed = pressed });

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}
