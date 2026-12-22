using System;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

/// <summary>
/// Windowed screenshot tool for visual review. Saves PNGs of the menu, a busy run and a kill in progress:
/// Godot --path . tests/Godot/benchmark/Capture.tscn -- out=C:/path/prefix size=1280x720 waves=0
///     types=Gremlin,Brute approach=12 (beats)
/// </summary>
public partial class Capture : Node
{
    private string _prefix = "user://capture";

    public override async void _Ready()
    {
        try
        {
            var size = new Vector2I(1280, 720);
            var waves = 0;
            var types = "Gremlin";
            var approach = 12f;
            var wait = 2.5;
            foreach (var argument in OS.GetCmdlineUserArgs())
            {
                var pair = argument.Split('=', 2);
                if (pair.Length != 2)
                {
                    continue;
                }

                switch (pair[0])
                {
                    case "out":
                        _prefix = pair[1];
                        break;
                    case "size" when pair[1].Split('x') is { Length: 2 } parts:
                        size = new Vector2I(int.Parse(parts[0]), int.Parse(parts[1]));
                        break;
                    case "waves":
                        waves = int.Parse(pair[1]);
                        break;
                    case "types":
                        types = pair[1];
                        break;
                    case "approach":
                        approach = float.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture);
                        break;
                    case "wait":
                        wait = double.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture);
                        break;
                }
            }

            DisplayServer.WindowSetSize(size);
            await CaptureMenu();
            await CaptureRun(waves, CaptureConfig(types, approach), wait);
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CaptureMenu()
    {
        var menu = GD.Load<PackedScene>("res://scenes/main/Main.tscn").Instantiate();
        AddChild(menu);
        await Wait(1.2);
        await Save("menu");
        menu.QueueFree();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task CaptureRun(int waves, DifficultyConfig config, double wait)
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 11;
        var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
        director.Config = config;
        AddChild(game);
        RenderFeatures.DisableFromArgs(game);
        for (var i = 0; i < waves; i++)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = false });
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        while (spawner.ActiveEnemies.Count < 6)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        await Wait(wait);
        await Save("run");
        var overdrive = game.GetNode<OverdriveController>("Overdrive");
        for (var hit = 0; hit < 12; hit++)
        {
            overdrive.Meter.RecordHit(Judgment.Great);
        }

        game.GetNode<RoninRumble.Ui.HudController>("DebugOverlay/Hud").SetOverdrive(overdrive.Meter.Charge, false, false);
        await Wait(0.1);
        await Save("charging");
        while (!overdrive.Meter.IsFull)
        {
            overdrive.Meter.RecordHit(Judgment.Perfect);
        }

        game.GetNode<RoninRumble.Ui.HudController>("DebugOverlay/Hud").SetOverdrive(1, true, false);
        await Wait(0.2);
        await Save("ready");
        Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = false });
        await Wait(0.8);
        await Save("overdrive");
        RhythmKit.Strike(game, spawner.ActiveEnemies[0]);
        await Wait(0.09);
        await Save("slash");
        await Wait(0.6);
        await Save("after");
        var run = GetNode<GameState>("/root/GameState").CurrentRun;
        while (run.Lives > 0)
        {
            run.LoseLife();
        }

        await Wait(1.2);
        await Save("gameover");
    }

    private static DifficultyConfig CaptureConfig(string types, float approach) =>
        RhythmKit.Config(types, notesPerBar: 3f, approachBeats: approach, diagonalChance: 0.5f, maxOnScreen: 8, bpm: 70f);

    private async Task Save(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var path = $"{_prefix}-{name}.png";
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"CAPTURE {path}");
    }

    private SignalAwaiter Wait(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds, true, false, true), SceneTreeTimer.SignalName.Timeout);
}
