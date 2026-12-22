using System;
using Godot;
using PulseRonin.Core;

namespace PulseRonin.Ui;

public partial class MainMenuController : Control
{
    private PanelContainer _mainMenuPanel = null!;
    private Control? _activePanel;
    private Control? _previousFocus;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer
        {
            AnchorRight = 0.43f,
            AnchorBottom = 1f,
            OffsetLeft = 32f,
            OffsetTop = 24f,
            OffsetRight = -32f,
            OffsetBottom = -24f
        };
        AddChild(center);

        _mainMenuPanel = UiStyle.CreatePanel(new Vector2(480, 500));
        center.AddChild(_mainMenuPanel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 24);
        margin.AddThemeConstantOverride("margin_top", 24);
        margin.AddThemeConstantOverride("margin_right", 24);
        margin.AddThemeConstantOverride("margin_bottom", 24);
        _mainMenuPanel.AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        margin.AddChild(content);
        content.AddChild(UiStyle.CreateLabel("PULSE RONIN", 42, UiStyle.Accent, HorizontalAlignment.Center));
        content.AddChild(UiStyle.CreateLabel("TYPE. STRIKE. SURVIVE.", 17, UiStyle.MutedText, HorizontalAlignment.Center));

        var playButton = AddButton(content, "PLAY", StartGame);
        AddButton(content, "LEADERBOARD", OpenLeaderboard);
        AddButton(content, "SETTINGS", OpenSettings);
        AddButton(content, "QUIT", () => GetNode<GameState>("/root/GameState").Quit());
        playButton.GrabFocus();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (_activePanel is null || inputEvent is InputEventKey { Echo: true } ||
            (!inputEvent.IsActionPressed("ui_cancel") && !inputEvent.IsActionPressed("pause")))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        UiStyle.PlayBack();
        if (_activePanel is SettingsPanel settingsPanel)
        {
            settingsPanel.Close();
        }
        else
        {
            ClosePanel();
        }
    }

    private Button AddButton(VBoxContainer content, string text, Action callback)
    {
        var button = UiStyle.CreateButton(text);
        button.Pressed += callback;
        content.AddChild(button);
        return button;
    }

    private void StartGame()
    {
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("res://scenes/game/Game.tscn");
    }

    private void OpenLeaderboard()
    {
        var panel = new LeaderboardPanel { Name = "LeaderboardPanel" };
        panel.Closed += ClosePanel;
        ShowPanel(panel);
    }

    private void OpenSettings()
    {
        var panel = new SettingsPanel { Name = "SettingsPanel" };
        panel.Closed += ClosePanel;
        ShowPanel(panel);
    }

    private void ShowPanel(Control panel)
    {
        _previousFocus = GetViewport().GuiGetFocusOwner();
        _activePanel = panel;
        _mainMenuPanel.Hide();
        AddChild(panel);
    }

    private void ClosePanel()
    {
        if (_activePanel is null)
        {
            return;
        }

        _activePanel.QueueFree();
        _activePanel = null;
        _mainMenuPanel.Show();
        _previousFocus?.GrabFocus();
        _previousFocus = null;
    }
}