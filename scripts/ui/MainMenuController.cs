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

    /// <summary>The title shows once per launch; coming back from a run goes straight to the menu.</summary>
    private static bool _titleShown;

    private TextureRect _logo = null!;
    private Label _prompt = null!;
    private Tween? _promptPulse;
    private Button _playButton = null!;
    private bool _onTitle;

    public bool IsOnTitle => _onTitle;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(UiStyle.CreateVignette());

        // ART_STYLE 11: the painted title, then the menu column under it.
        _logo = new TextureRect
        {
            Name = "Logo", Texture = GD.Load<Texture2D>("res://assets/ui/logo.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_logo);
        _prompt = UiStyle.CreateLabel("PRESS ANY KEY", 22, UiStyle.Text, HorizontalAlignment.Center);
        _prompt.Name = "Prompt";
        _prompt.SetAnchorsPreset(LayoutPreset.CenterTop);
        _prompt.AnchorTop = _prompt.AnchorBottom = 0.74f;
        _prompt.OffsetLeft = -300;
        _prompt.OffsetRight = 300;
        AddChild(_prompt);

        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        center.AnchorTop = 0.31f;
        AddChild(center);
        _mainMenuPanel = UiStyle.CreatePanel(new Vector2(440, 0));
        center.AddChild(_mainMenuPanel);
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, 20);
        }

        _mainMenuPanel.AddChild(margin);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        margin.AddChild(content);
        var save = GetNode<SaveSystem>("/root/SaveSystem");
        _playButton = AddButton(content, "PLAY", StartGame);
        AddButton(content, save.AttemptedDaily(SaveSystem.UtcToday) ? "DAILY SEED  (RETRY, UNRANKED)" : "DAILY SEED", StartDaily);
        AddButton(content, "PRACTICE", OpenPractice);
        AddButton(content, "LEADERBOARD", OpenLeaderboard);
        AddButton(content, "SETTINGS", OpenSettings);
        AddButton(content, "QUIT", () => GetNode<GameState>("/root/GameState").Quit());

        // TECH_DESIGN 13: the build version in the menu corner.
        var version = UiStyle.CreateLabel($"v{ProjectSettings.GetSetting("application/config/version")}", 14, UiStyle.MutedText,
            HorizontalAlignment.Right);
        version.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        version.OffsetLeft = -200f;
        version.OffsetTop = -36f;
        version.OffsetRight = -16f;
        version.OffsetBottom = -12f;
        AddChild(version);

        if (_titleShown)
        {
            ShowMenu(animate: false);
        }
        else
        {
            ShowTitle();
        }
    }

    /// <summary>Leaves the title for the menu: the logo eases up and the button column appears.</summary>
    public void ShowMenu(bool animate = true)
    {
        _onTitle = false;
        _titleShown = true;
        _promptPulse?.Kill();
        _prompt.Hide();
        _mainMenuPanel.Show();
        _playButton.GrabFocus();
        PlaceLogo(0.02f, 0.27f, animate);
    }

    private void ShowTitle()
    {
        _onTitle = true;
        _mainMenuPanel.Hide();
        PlaceLogo(0.16f, 0.62f, false);
        _promptPulse = CreateTween().SetLoops();
        _promptPulse.TweenProperty(_prompt, "modulate", new Color(1f, 1f, 1f, 0.35f), 0.8).SetTrans(Tween.TransitionType.Sine);
        _promptPulse.TweenProperty(_prompt, "modulate", Colors.White, 0.8).SetTrans(Tween.TransitionType.Sine);
    }

    /// <summary>Anchors the logo between <paramref name="top"/> and <paramref name="bottom"/> (fractions of the height).</summary>
    private void PlaceLogo(float top, float bottom, bool animate)
    {
        _logo.AnchorLeft = 0.12f;
        _logo.AnchorRight = 0.88f;
        if (!animate)
        {
            _logo.AnchorTop = top;
            _logo.AnchorBottom = bottom;
            return;
        }

        var tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(_logo, "anchor_top", top, 0.35);
        tween.TweenProperty(_logo, "anchor_bottom", bottom, 0.35);
    }
    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (_onTitle && inputEvent is InputEventKey { Pressed: true, Echo: false } or InputEventJoypadButton { Pressed: true } or
                InputEventMouseButton { Pressed: true })
        {
            GetViewport().SetInputAsHandled();
            UiStyle.PlaySelect();
            ShowMenu();
            return;
        }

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