using System;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

/// <summary>GDD 10 Practice: pick a wave (held, never advancing), no score saved. Also replays the tutorial.</summary>
public partial class PracticePanel : Control
{
    // The cached instance GameState pins for the app lifetime (see GameState.PinnedResources).
    private DifficultyConfig _config = null!;
    private Label _description = null!;
    private HSlider _wave = null!;

    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _config = GD.Load<DifficultyConfig>("res://data/difficulty_config.tres");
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
        content.AddChild(UiStyle.CreateLabel("Pick a wave to drill. It never advances, and scores are not saved.", 16,
            UiStyle.MutedText, HorizontalAlignment.Center));

        _wave = UiStyle.CreateSlider(1, RunSetup.MaxPracticeWave, 1, 1);
        _wave.Name = "WaveSlider";
        _description = UiStyle.CreateLabel(string.Empty, 17, UiStyle.Text, HorizontalAlignment.Center);
        _description.CustomMinimumSize = new Vector2(0, 52);
        _wave.ValueChanged += _ => Describe();
        content.AddChild(_wave);
        content.AddChild(_description);
        Describe();

        var start = UiStyle.CreateButton("START PRACTICE");
        start.Pressed += () => Launch(RunSetup.Practice((int)_wave.Value));
        content.AddChild(start);
        var tutorial = UiStyle.CreateButton("REPLAY TUTORIAL");
        tutorial.Pressed += () => Launch(RunSetup.Tutorial());
        content.AddChild(tutorial);
        var back = UiStyle.CreateButton("BACK");
        back.Pressed += () => Closed?.Invoke();
        content.AddChild(back);
        _wave.GrabFocus();
    }

    private void Describe()
    {
        var wave = (int)_wave.Value;
        var data = _config.Waves[Math.Min(wave, _config.Waves.Count) - 1];
        var rhythm = $"{data.Bpm:0} BPM, {data.ApproachBeats:0.#}-beat approach";
        var enemies = string.Join(", ", data.EnemyTypes);
        var warden = _config.WardenEveryWaves > 0 && wave % _config.WardenEveryWaves == 0 ? " + the Warden" : string.Empty;
        _description.Text = $"WAVE {wave}\n{rhythm}  ·  {enemies}{warden}";
    }

    private void Launch(RunSetup setup)
    {
        var assist = GetNode<SettingsService>("/root/Settings").CurrentSettings.AssistMode;
        GetNode<GameState>("/root/GameState").Setup = setup.WithAssist(assist);
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("res://scenes/game/Game.tscn");
    }
}
