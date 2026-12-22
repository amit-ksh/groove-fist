using System;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

/// <summary>GDD 10 Practice: pick how far into a run to drill (held there), no score saved. Also replays the tutorial.</summary>
public partial class PracticePanel : Control
{
    // The cached instance GameState pins for the app lifetime (see GameState.PinnedResources).
    private DifficultyConfig _config = null!;
    private DifficultyCurve _curve = null!;
    private Label _description = null!;
    private HSlider _minute = null!;

    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _config = GD.Load<DifficultyConfig>("res://data/difficulty_config.tres");
        _curve = DifficultyDirector.BuildCurve(_config);
        AddChild(UiStyle.CreateDimmer());

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var panel = UiStyle.CreatePanel(new Vector2(560, 0));
        center.AddChild(panel);
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 32);
        }

        margin.AddThemeConstantOverride("margin_top", 24);
        margin.AddThemeConstantOverride("margin_bottom", 24);
        panel.AddChild(margin);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        margin.AddChild(content);
        content.AddChild(UiStyle.CreateLabel("PRACTICE", 32, UiStyle.Accent, HorizontalAlignment.Center));
        content.AddChild(UiStyle.CreateLabel("Pick how far into a run to drill. The speed holds there, and scores are not saved.", 16,
            UiStyle.MutedText, HorizontalAlignment.Center));

        _minute = UiStyle.CreateSlider(0, RunSetup.MaxPracticeMinute, 1, 0);
        _minute.Name = "MinuteSlider";
        _description = UiStyle.CreateLabel(string.Empty, 17, UiStyle.Text, HorizontalAlignment.Center);
        _description.CustomMinimumSize = new Vector2(0, 52);
        _minute.ValueChanged += _ => Describe();
        content.AddChild(_minute);
        content.AddChild(_description);
        Describe();

        var start = UiStyle.CreateButton("START PRACTICE");
        start.Pressed += () => Launch(RunSetup.Practice((int)_minute.Value));
        content.AddChild(start);
        var tutorial = UiStyle.CreateButton("REPLAY TUTORIAL");
        tutorial.Pressed += () => Launch(RunSetup.Tutorial());
        content.AddChild(tutorial);
        var back = UiStyle.CreateButton("BACK");
        back.Pressed += () => Closed?.Invoke();
        content.AddChild(back);
        _minute.GrabFocus();
    }

    private void Describe()
    {
        var seconds = (int)_minute.Value * 60;
        var stage = _curve.Stages[_curve.StageAt(seconds)];
        var enemies = string.Join(", ", stage.EnemyTypes);
        var warden = seconds > 0 && _config.WardenEverySeconds > 0 && seconds % (int)_config.WardenEverySeconds == 0
            ? " + the Warden" : string.Empty;
        var speed = (int)Math.Round(_curve.Intensity(seconds) * 100d);
        _description.Text = $"{RunClock.Format(seconds)} INTO A RUN  ·  SPEED {speed}%\n{stage.Settings.Unlocks}  ·  {enemies}{warden}";
    }

    private void Launch(RunSetup setup)
    {
        var assist = GetNode<SettingsService>("/root/Settings").CurrentSettings.AssistMode;
        GetNode<GameState>("/root/GameState").Setup = setup.WithAssist(assist);
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("res://scenes/game/Game.tscn");
    }
}
