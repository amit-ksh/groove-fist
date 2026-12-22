using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Core;
using RoninRumble.Fx;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;
using RoninRumble.Ui;

namespace RoninRumble.Tests;

public partial class SettingsTest : Node
{
    private SettingsService _settings = null!;
    private GameState _state = null!;

    public override async void _Ready()
    {
        try
        {
            _settings = GetNode<SettingsService>("/root/Settings");
            _state = GetNode<GameState>("/root/GameState");
            await CheckRebinding();
            await CheckAccessibility();
            await CheckAssist();
            await CheckDeviceGlyphs();
            _settings.Update(new GameSettings());
            GD.Print("PASS: rebinding with swap and reset, accessibility options, assist mode, device glyphs, debug overlay.");
            _state.Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            _settings.Update(new GameSettings());
            _state.Quit(1);
        }
    }

    private async Task CheckRebinding()
    {
        var panel = new ControlsPanel();
        AddChild(panel);
        await Frame();
        var button = panel.FindChild("Bind_dir_up", true, false) as Button;
        Check(button is not null && button.Text == "W", $"dir_up should show W, shows {button?.Text}.");
        button!.EmitSignal(BaseButton.SignalName.Pressed);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F, Keycode = Key.F, Pressed = true });
        await Frame();
        Check(_settings.KeyFor("dir_up") == Key.F && button.Text == "F", "Capturing F did not rebind dir_up.");

        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F, Pressed = true });
        await Frame();
        Check(Input.IsActionPressed("dir_up"), "The game does not respond to the new key.");
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F, Pressed = false });
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = true });
        await Frame();
        Check(!Input.IsActionPressed("dir_up"), "The old key still triggers dir_up.");
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = false });

        // Taking S (dir_down's key) swaps dir_down onto F.
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.S, Pressed = true });
        await Frame();
        Check(_settings.KeyFor("dir_up") == Key.S && _settings.KeyFor("dir_down") == Key.F, "A taken key must swap.");

        var game = await StartGame(RunSetup.Default);
        var legend = game.GetNode<RichTextLabel>("DebugOverlay/KeyLegend").GetParsedText();
        Check(legend.Contains("↑ S") && legend.Contains("↓ F"), $"The legend ignores rebinds: '{legend}'.");
        game.QueueFree();

        _settings.ResetBindings();
        Check(_settings.KeyFor("dir_up") == Key.W && _settings.KeyFor("dir_down") == Key.S, "Reset did not restore defaults.");
        panel.QueueFree();
        await Frame();
    }

    private async Task CheckAccessibility()
    {
        _settings.Update(_settings.CurrentSettings with { ShakeScale = 0.25 });
        var game = await StartGame(RunSetup.Default);
        Check(Math.Abs(game.GetNode<CombatFeedback>("CombatFeedback").ShakeScale - 0.25f) < 1e-6, "Shake slider not applied.");

        _settings.Update(_settings.CurrentSettings with { ReduceFlashes = true });
        var debug = game.GetNode<Label>("DebugOverlay/InputDebugLabel");
        Check(!debug.Visible, "The debug overlay must start hidden.");
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F1, Pressed = true });
        await Frame();
        Check(debug.Visible, "F1 must open the debug overlay in debug builds.");
        game.QueueFree();
        await Frame();
        _settings.Update(new GameSettings());
    }

    private async Task CheckAssist()
    {
        _settings.Update(_settings.CurrentSettings with { AssistMode = true });
        var setup = RunSetup.Endless().WithAssist(true) with { Countdown = false };
        var game = await StartGame(setup);
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        await Until(() => spawner.ActiveEnemies.Count > 0);
        var enemy = spawner.ActiveEnemies[0];
        Check(Math.Abs(spawner.WindowScale - Judge.AssistScale) < 1e-9, "Assist must widen the timing windows.");
        Check(RhythmKit.Strike(game, enemy, 0.16) == Judgment.Good, "With Assist a strike 160 ms late is still Good.");
        var run = _state.CurrentRun;
        while (!run.IsGameOver)
        {
            run.LoseLife();
        }

        await Frame();
        var content = "GameOverLayer/GameOver/CenterContainer/Panel/Content";
        Check(game.GetNode<Button>($"{content}/ButtonRow/SaveScoreButton").Disabled &&
              game.GetNode<Label>($"{content}/StatusLabel").Text.StartsWith("ASSISTED", StringComparison.Ordinal),
            "Assisted runs must be marked and unranked.");
        GetTree().Paused = false;
        game.QueueFree();
        await Frame();
        _settings.Update(new GameSettings());
    }

    private async Task CheckDeviceGlyphs()
    {
        var glyphs = GetNode<DeviceGlyphService>("/root/DeviceGlyphs");
        var game = await StartGame(RunSetup.Default);
        var legend = game.GetNode<RichTextLabel>("DebugOverlay/KeyLegend");
        Check(glyphs.LabelFor("overdrive") == "SPACE" && glyphs.LabelFor("dir_up") == "W", "Keyboard labels wrong.");
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = true });
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = false });
        await Frame();
        Check(glyphs.Device == InputDevice.Gamepad, "A pad button must switch to gamepad glyphs.");
        Check(glyphs.LabelFor("overdrive") == "LB" && glyphs.LabelFor("dir_up") == "D-PAD ↑" && glyphs.LabelFor("retry") == "A",
            "Gamepad labels wrong.");
        Check(legend.GetParsedText().Contains("D-PAD") && legend.GetParsedText().Contains("diagonal"), $"Legend: '{legend.GetParsedText()}'.");
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = false });
        await Frame();
        Check(glyphs.Device == InputDevice.Keyboard && legend.GetParsedText().Contains("↑ W"), "Keys must switch back.");
        game.QueueFree();
        await Frame();
    }

    private async Task<Node> StartGame(RunSetup setup)
    {
        _state.Setup = setup;
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        AddChild(game);
        await Frame();
        return game;
    }

    private async Task Until(Func<bool> condition)
    {
        for (var frame = 0; frame < 2000 && !condition(); frame++)
        {
            await Frame();
        }

        Check(condition(), "Condition not met in time.");
    }

    private SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}
