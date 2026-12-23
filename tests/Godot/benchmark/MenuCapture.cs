using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using GrooveFist.Core;
using GrooveFist.Gameplay.Core;

namespace GrooveFist.Tests;

/// <summary>
/// Windowed screenshots of the menus and run openings for visual review:
/// Godot --path . tests/Godot/benchmark/MenuCapture.tscn -- out=C:/path/prefix size=1920x1080 save=user://capture-save.json
///     settings=user://capture-settings.json (keeps the player's own settings file untouched)
/// </summary>
public partial class MenuCapture : Node
{
    private string _prefix = "user://menu";

    public override async void _Ready()
    {
        try
        {
            var size = new Vector2I(1280, 720);
            foreach (var argument in OS.GetCmdlineUserArgs())
            {
                if (argument.StartsWith("out=", StringComparison.Ordinal))
                {
                    _prefix = argument[4..];
                }
                else if (argument.StartsWith("size=", StringComparison.Ordinal) && argument[5..].Split('x') is { Length: 2 } parts)
                {
                    size = new Vector2I(int.Parse(parts[0]), int.Parse(parts[1]));
                }
            }

            DisplayServer.WindowSetSize(size);
            var main = GD.Load<PackedScene>("res://scenes/main/Main.tscn").Instantiate();
            AddChild(main);
            await Wait(0.8);
            await Save("title");
            main.GetNode<GrooveFist.Ui.MainMenuController>("MenuLayer/MainMenu").ShowMenu();
            await Wait(0.5);
            await Save("menu");
            await Open(main, "LEADERBOARD", "leaderboard");
            Press(main, "SETTINGS");
            await Wait(0.3);
            await Save("settings");
            Press(main, "CONTROLS");
            await Wait(0.3);
            await Save("controls");
            Press(main, "BACK");
            await Wait(0.2);
            Press(main, "BACK");
            await Wait(0.2);
            main.QueueFree();

            var state = GetNode<GameState>("/root/GameState");
            state.Setup = RunSetup.Tutorial();
            var tutorial = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
            AddChild(tutorial);
            await Wait(2.5);
            await Save("tutorial");
            tutorial.QueueFree();
            await Wait(0.1);

            state.Setup = RunSetup.Endless();
            var run = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
            AddChild(run);
            await Wait(0.4);
            await Save("countdown");
            await Wait(3.2);
            Input.ParseInputEvent(new InputEventAction { Action = "pause", Pressed = true });
            await Wait(0.3);
            await Save("pause");
            Input.ParseInputEvent(new InputEventAction { Action = "pause", Pressed = true });
            await Wait(0.3);
            while (!state.CurrentRun.IsGameOver)
            {
                state.CurrentRun.LoseLife();
            }

            await Wait(0.6);
            await Save("gameover");
            var name = run.GetNode<LineEdit>("GameOverLayer/GameOver/%NameInput");
            name.Text = "Newbie";
            name.EmitSignal(LineEdit.SignalName.TextChanged, name.Text);
            await Wait(0.2);
            await Save("gameover-name");
            // A name already on this PC: the first SAVE asks to confirm adding the score to that player.
            GetNode<SaveSystem>("/root/SaveSystem").RecordPlayer("Newbie");
            name.EmitSignal(LineEdit.SignalName.TextChanged, name.Text);
            run.GetNode<Button>("GameOverLayer/GameOver/%SaveScoreButton").EmitSignal(BaseButton.SignalName.Pressed);
            await Wait(0.2);
            await Save("gameover-confirm");
            GetTree().Paused = false;
            run.QueueFree();
            state.Setup = RunSetup.Default;
            state.Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task Open(Node main, string button, string name)
    {
        var target = main.FindChildren("*", nameof(Button), true, false).Cast<Button>().First(b => b.Text == button);
        target.EmitSignal(BaseButton.SignalName.Pressed);
        await Wait(0.3);
        await Save(name);
        var back = main.FindChildren("*", nameof(Button), true, false).Cast<Button>().Last(b => b.Text == "BACK");
        back.EmitSignal(BaseButton.SignalName.Pressed);
        await Wait(0.2);
    }

    private static void Press(Node root, string text) =>
        root.FindChildren("*", nameof(Button), true, false).Cast<Button>().Last(b => b.Text == text && b.IsVisibleInTree())
            .EmitSignal(BaseButton.SignalName.Pressed);

    private async Task Save(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_prefix}-{name}.png");
        GD.Print($"CAPTURE {_prefix}-{name}.png");
    }

    private SignalAwaiter Wait(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds, true, false, true), SceneTreeTimer.SignalName.Timeout);
}
