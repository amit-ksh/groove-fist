using System;
using Godot;
using RoninRumble.Core;

namespace RoninRumble.Ui;

public partial class PauseMenuController : Control
{
    private Button _resumeButton = null!;
    private SettingsPanel? _settingsPanel;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(UiStyle.CreateDimmer());

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = UiStyle.CreatePanel(new Vector2(560, 480));
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 48);
        margin.AddThemeConstantOverride("margin_top", 32);
        margin.AddThemeConstantOverride("margin_right", 48);
        margin.AddThemeConstantOverride("margin_bottom", 32);
        panel.AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        margin.AddChild(content);
        content.AddChild(UiStyle.CreateLabel("PAUSED", 36, UiStyle.Accent, HorizontalAlignment.Center));
        _resumeButton = AddButton(content, "RESUME", Resume);
        AddButton(content, "RESTART", Restart);
        AddButton(content, "SETTINGS", OpenSettings);
        AddButton(content, "QUIT TO MENU", QuitToMenu);
        Hide();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventKey { Echo: true })
        {
            return;
        }

        var isPausePressed = inputEvent.IsActionPressed("pause");
        var isCancelPressed = inputEvent.IsActionPressed("ui_cancel");
        if (!isPausePressed && (!isCancelPressed || (!Visible && _settingsPanel is null)))
        {
            return;
        }

        if (GetNode<Control>("../../GameOverLayer/GameOver").Visible)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (_settingsPanel is not null)
        {
            UiStyle.PlayBack();
            _settingsPanel.Close();
        }
        else if (Visible)
        {
            UiStyle.PlayBack();
            Resume();
        }
        else
        {
            Pause();
        }
    }

    private Button AddButton(VBoxContainer content, string text, Action callback)
    {
        var button = UiStyle.CreateButton(text);
        button.Pressed += callback;
        content.AddChild(button);
        return button;
    }

    private void Pause()
    {
        GetNode<GameState>("/root/GameState").IsPaused = true;
        GetTree().Paused = true;
        Show();
        _resumeButton.GrabFocus();
    }

    private void Resume()
    {
        GetNode<GameState>("/root/GameState").IsPaused = false;
        GetTree().Paused = false;
        Hide();
    }

    private void Restart()
    {
        Resume();
        GetTree().ReloadCurrentScene();
    }

    private void OpenSettings()
    {
        var panel = new SettingsPanel { Name = "SettingsPanel" };
        panel.Closed += CloseSettings;
        _settingsPanel = panel;
        AddChild(panel);
    }

    private void CloseSettings()
    {
        _settingsPanel?.QueueFree();
        _settingsPanel = null;
        if (Visible)
        {
            _resumeButton.GrabFocus();
        }
    }

    private void QuitToMenu()
    {
        Resume();
        GetTree().ChangeSceneToFile("res://scenes/main/Main.tscn");
    }
}