using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using GrooveFist.Combos;
using GrooveFist.Core;
using GrooveFist.Gameplay;

namespace GrooveFist.Tools;

/// <summary>
/// Plays a real session through the real input path, like a good human player: title, menu, PLAY, a run typed at
/// human speed with the odd slip, Overdrive when it is full, then the name at Game Over. Prints "MARK label seconds"
/// (movie time) at key moments so the trailer edit can find them.
///   take=gameplay: one natural run with the music, until the player is overwhelmed.
///   take=trailer: the run jumps ahead through the stages (debug F2) to show every enemy and combo kind quickly.
/// </summary>
public partial class DemoPilot : Node
{
    private static readonly Dictionary<GameKey, StringName> Actions = new()
    {
        [GameKey.Up] = "dir_up", [GameKey.Down] = "dir_down", [GameKey.Left] = "dir_left", [GameKey.Right] = "dir_right",
        [GameKey.A] = "act_a", [GameKey.B] = "act_b", [GameKey.C] = "act_c", [GameKey.D] = "act_d"
    };

    private readonly Random _random = new(36);
    private ulong _startFrame;
    private bool _trailer;
    private int _enemiesTyped;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _trailer = OS.GetCmdlineUserArgs().Contains("take=trailer");
        _startFrame = Engine.GetProcessFrames();
        try
        {
            await Session();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
        }

        GetTree().Quit();
    }

    private async Task Session()
    {
        await Wait(_trailer ? 7.5 : 4.0);
        Mark("title-end");
        TapKey(Key.Space);
        await Wait(_trailer ? 1.6 : 2.2);
        Mark("menu");
        var play = GetTree().CurrentScene.FindChildren("*", nameof(Button), true, false).Cast<Button>().First(b => b.Text == "PLAY");
        play.GrabFocus();
        await Wait(0.5);
        Input.ParseInputEvent(new InputEventAction { Action = "ui_accept", Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = "ui_accept", Pressed = false });
        await Until(() => GetTree().CurrentScene?.Name == "Game", 5);
        Mark("run-start");
        await Run(GetTree().CurrentScene);
        await GameOver();
    }

    private async Task Run(Node game)
    {
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        var overdrive = game.GetNode<OverdriveController>("Overdrive");
        var run = GetNode<GameState>("/root/GameState").CurrentRun;
        // The pilot keeps its own clock (movie seconds since the run opened): F2 moves the game's clock forward.
        var opened = Engine.GetProcessFrames();
        double Clock() => (Engine.GetProcessFrames() - opened) / 60.0;
        // The trailer's jumps: (pilot seconds, label). Each F2 skips to the next stage's start; the Warden is due at
        // 180 s, so the jump to 220 s brings it in.
        var jumps = new Queue<(double At, string Label)>(_trailer
            ? new[] { (17d, "chords"), (29d, "holds"), (41d, "mash"), (53d, "reverse-warden"), (70d, "ghosts") }
            : Array.Empty<(double, string)>());
        var tiredAt = _trailer ? 88d : 215d;
        while (!run.IsGameOver)
        {
            if (jumps.Count > 0 && Clock() >= jumps.Peek().At)
            {
                Mark($"jump-{jumps.Dequeue().Label}");
                TapKey(Key.F2);
            }

            if (overdrive.Meter.IsFull && !overdrive.IsActive && spawner.ActiveEnemies.Count >= 3 && Clock() > 45d)
            {
                Mark("overdrive");
                Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = true });
                Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = false });
            }

            var target = spawner.ActiveEnemies
                .Where(enemy => enemy.IsActive && !enemy.IsDecoy)
                .OrderBy(enemy => enemy.GlobalPosition.LengthSquared())
                .FirstOrDefault();
            if (target is null)
            {
                await Frame();
                continue;
            }

            // Past the take's length the player tires: slower and slower, until the club wins.
            var fatigue = Math.Min(0.6, Math.Max(0d, Clock() - tiredAt) * 0.02);
            await Type(target, fatigue);
            await Wait(Jitter(0.12, 0.2) + fatigue);
        }

        Mark("game-over");
    }

    /// <summary>Types one enemy's combo with human timing; now and then slips mid-combo and starts it again.</summary>
    private async Task Type(EnemyController enemy, double fatigue)
    {
        var slip = ++_enemiesTyped % 9 == 4;
        foreach (var phase in enemy.Combo.ExpectedInputs())
        {
            foreach (var element in phase.Elements)
            {
                if (!enemy.IsActive || GetNode<GameState>("/root/GameState").CurrentRun.IsGameOver)
                {
                    return;
                }

                switch (element)
                {
                    case Tap tap:
                        await Press(tap.Key, 0.05);
                        break;
                    case Chord chord:
                        foreach (var key in chord.Keys)
                        {
                            Send(key, true);
                        }

                        await Wait(0.07);
                        foreach (var key in chord.Keys)
                        {
                            Send(key, false);
                        }

                        break;
                    case Hold hold:
                        await Press(hold.Key, hold.Seconds + 0.1);
                        break;
                    case Mash mash:
                        for (var i = 0; i < mash.Count; i++)
                        {
                            await Press(mash.Key, 0.04);
                            await Wait(0.05);
                        }

                        break;
                }

                if (slip && enemy.HasStartedCombo)
                {
                    // A wrong key mid-combo: the tag blinks red, the hero whiffs and the combo starts over.
                    slip = false;
                    Mark("slip");
                    await Wait(0.12);
                    await Press(Enum.GetValues<GameKey>().First(key => !ExpectsNext(enemy, key)), 0.05);
                    await Wait(0.35);
                    await Type(enemy, fatigue);
                    return;
                }

                await Wait(Jitter(0.09, 0.15) + fatigue);
            }
        }
    }

    /// <summary>Picks a slip key that is surely wrong: a direction or action key not used anywhere in the combo.</summary>
    private static bool ExpectsNext(EnemyController enemy, GameKey key) =>
        enemy.Combo.ExpectedInputs().SelectMany(phase => phase.Elements).Any(element => element switch
        {
            Tap tap => tap.Key == key,
            Chord chord => chord.Keys.Contains(key),
            Hold hold => hold.Key == key,
            Mash mash => mash.Key == key,
            _ => true
        });

    private async Task GameOver()
    {
        await Wait(2.2);
        Mark("name");
        foreach (var letter in "GROOVY")
        {
            var key = (Key)letter;
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Unicode = letter, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Unicode = letter, Pressed = false });
            await Wait(Jitter(0.14, 0.22));
        }

        await Wait(0.6);
        TapKey(Key.Enter);
        Mark("saved");
        await Wait(4.5);
        Mark("end");
    }

    private async Task Press(GameKey key, double seconds)
    {
        Send(key, true);
        await Wait(seconds);
        Send(key, false);
    }

    private static void Send(GameKey key, bool pressed) =>
        Input.ParseInputEvent(new InputEventAction { Action = Actions[key], Pressed = pressed });

    private static void TapKey(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
    }

    private double Jitter(double low, double high) => low + _random.NextDouble() * (high - low);

    private void Mark(string label) => GD.Print($"MARK {label} {(Engine.GetProcessFrames() - _startFrame) / 60.0:0.000}");

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    // Process frames, not timers: in Movie Maker every frame is exactly 1/60 s of movie, and timers would stall while
    // the tree is paused (Game Over).
    private async Task Wait(double seconds)
    {
        var end = Engine.GetProcessFrames() + (ulong)Math.Max(1, Math.Round(seconds * 60));
        while (Engine.GetProcessFrames() < end)
        {
            await Frame();
        }
    }

    private async Task Until(Func<bool> condition, double timeout)
    {
        var end = Engine.GetProcessFrames() + (ulong)(timeout * 60);
        while (!condition())
        {
            if (Engine.GetProcessFrames() > end)
            {
                throw new TimeoutException("The game did not reach the expected screen.");
            }

            await Frame();
        }
    }
}
