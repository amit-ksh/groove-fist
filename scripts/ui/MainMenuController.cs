using System;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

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
        content.AddChild(UiStyle.CreateLabel("RONIN RUMBLE", 42, UiStyle.Accent, HorizontalAlignment.Center));
        content.AddChild(UiStyle.CreateLabel("TYPE. STRIKE. SURVIVE.", 17, UiStyle.MutedText, HorizontalAlignment.Center));

        var save = GetNode<SaveSystem>("/root/SaveSystem");
        var playButton = AddButton(content, "PLAY", StartGame);
        AddButton(content, save.AttemptedDaily(SaveSystem.UtcToday) ? "DAILY SEED  (RETRY, UNRANKED)" : "DAILY SEED", StartDaily);
        AddButton(content, "PRACTICE", OpenPractice);
        AddButton(content, "LEADERBOARD", OpenLeaderboard);
        AddButton(content, "SETTINGS", OpenSettings);
        AddButton(content, "QUIT", () => GetNode<GameState>("/root/GameState").Quit());
        playButton.GrabFocus();

        // TECH_DESIGN 13: the build version in the menu corner.
        var version = UiStyle.CreateLabel($"v{ProjectSettings.GetSetting("application/config/version")}", 14, UiStyle.MutedText,
            HorizontalAlignment.Right);
        version.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        version.OffsetLeft = -200f;
        version.OffsetTop = -36f;
        version.OffsetRight = -16f;
        version.OffsetBottom = -12f;
        AddChild(version);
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

    /// <summary>The first Play of a fresh install goes through the tutorial, which then starts Endless.</summary>
    private void StartGame() => Launch(GetNode<SaveSystem>("/root/SaveSystem").TutorialDone ? RunSetup.Endless() : RunSetup.Tutorial());

    /// <summary>GDD 10: the first Daily attempt of the UTC day is ranked; it is used up as soon as it starts.</summary>
    private void StartDaily()
    {
        var save = GetNode<SaveSystem>("/root/SaveSystem");
        var today = SaveSystem.UtcToday;
        var first = !save.AttemptedDaily(today);
        if (first)
        {
            save.MarkDailyAttempt(today);
        }

        Launch(RunSetup.Daily(today, first));
    }

    private void Launch(RunSetup setup)
    {
        var assist = GetNode<SettingsService>("/root/Settings").CurrentSettings.AssistMode;
        GetNode<GameState>("/root/GameState").Setup = setup.WithAssist(assist);
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("res://scenes/game/Game.tscn");
    }

    private void OpenPractice()
    {
        var panel = new PracticePanel { Name = "PracticePanel" };
        panel.Closed += ClosePanel;
        ShowPanel(panel);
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