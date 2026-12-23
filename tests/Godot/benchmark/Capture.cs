using System;
using System.Threading.Tasks;
using Godot;
using GrooveFist.Combos;
using GrooveFist.Core;
using GrooveFist.Gameplay;
using GrooveFist.Inputs;

namespace GrooveFist.Tests;

/// <summary>
/// Windowed screenshot tool for visual review. Saves PNGs of the menu, a busy run and a kill in progress:
/// Godot --path . tests/Godot/benchmark/Capture.tscn -- out=C:/path/prefix size=1280x720 stages=0
///     types=Gremlin,Brute unlocks=Tap,Chord,Reverse modifiers=0.5
/// </summary>
public partial class Capture : Node
{
    private string _prefix = "user://capture";

    public override async void _Ready()
    {
        try
        {
            var size = new Vector2I(1280, 720);
            var stages = 0;
            var types = "Gremlin";
            var unlocks = "Tap,Chord";
            var modifiers = 0f;
            var approach = 30f;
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
                    case "stages":
                        stages = int.Parse(pair[1]);
                        break;
                    case "types":
                        types = pair[1];
                        break;
                    case "unlocks":
                        unlocks = pair[1];
                        break;
                    case "approach":
                        approach = float.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture);
                        break;
                    case "wait":
                        wait = double.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture);
                        break;
                    case "modifiers":
                        modifiers = float.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture);
                        break;
                }
            }

            DisplayServer.WindowSetSize(size);
            await CaptureMenu();
            await CaptureRun(stages, CaptureConfig(types, unlocks, modifiers, approach), wait);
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

    private async Task CaptureRun(int stages, DifficultyConfig config, double wait)
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 11;
        var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
        director.Config = config;
        AddChild(game);
        RenderFeatures.DisableFromArgs(game);
        for (var i = 0; i < stages; i++)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = true });
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = false });
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        // Kills now pace the spawns (Step 29), so a crowd of 6 may never form; take what is there after 8 s.
        var deadline = Time.GetTicksMsec() + 8000;
        while (spawner.ActiveEnemies.Count < 6 && Time.GetTicksMsec() < deadline)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        await Wait(wait);
        await Save("run");
        var overdrive = game.GetNode<OverdriveController>("Overdrive");
        for (var kill = 0; kill < 12; kill++)
        {
            overdrive.Meter.RecordKill(1);
        }

        game.GetNode<GrooveFist.Ui.HudController>("DebugOverlay/Hud").SetOverdrive(overdrive.Meter.Charge, false, false);
        await Wait(0.1);
        await Save("charging");
        overdrive.Meter.RecordKill(5);
        game.GetNode<GrooveFist.Ui.HudController>("DebugOverlay/Hud").SetOverdrive(1, true, false);
        await Wait(0.2);
        await Save("ready");
        Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = false });
        await Wait(0.8);
        await Save("overdrive");
        var target = spawner.ActiveEnemies[0];
        foreach (var phase in target.Combo.ExpectedInputs())
        {
            foreach (var element in phase.Elements)
            {
                switch (element)
                {
                    case Tap tap:
                        Press(target, tap.Key);
                        break;
                    case Chord chord:
                        target.Feed(new InputFrame(new[] { chord.Keys[0], chord.Keys[1] }, Array.Empty<GameKey>(),
                            Time.GetTicksUsec() / 1_000_000d));
                        break;
                }
            }
        }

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

    private static DifficultyConfig CaptureConfig(string types, string unlocks, float modifiers, float approach)
    {
        var stage = new DifficultyStageData
        {
            AtSeconds = 0, BudgetMin = 3, BudgetMax = 5, Population = 8, RespawnDelay = 0.5f, ApproachTime = approach,
            Unlocks = new Godot.Collections.Array<string>(unlocks.Split(',')),
            EnemyTypes = new Godot.Collections.Array<string>(types.Split(',')),
            ModifierChance = modifiers
        };
        return new DifficultyConfig { Stages = new Godot.Collections.Array<DifficultyStageData> { stage } };
    }

    private async Task Save(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var path = $"{_prefix}-{name}.png";
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"CAPTURE {path}");
    }

    private static void Press(EnemyController enemy, GameKey key) =>
        enemy.Feed(new InputFrame(new[] { key }, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));

    private SignalAwaiter Wait(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds, true, false, true), SceneTreeTimer.SignalName.Timeout);
}
