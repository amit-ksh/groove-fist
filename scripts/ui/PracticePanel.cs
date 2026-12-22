using System;
using Godot;
using PulseRonin.Core;
using PulseRonin.Gameplay;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Ui;

/// <summary>GDD 10 Practice: pick a tier (held, never advancing), no score saved. Also replays the tutorial.</summary>
public partial class PracticePanel : Control
{
    // The cached instance GameState pins for the app lifetime (see GameState.PinnedResources).
    private DifficultyConfig _config = null!;
    private Label _description = null!;
    private HSlider _tier = null!;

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
        content.AddChild(UiStyle.CreateLabel("Pick a tier to drill. It never advances, and scores are not saved.", 16,
            UiStyle.MutedText, HorizontalAlignment.Center));

        _tier = UiStyle.CreateSlider(1, RunSetup.MaxPracticeTier, 1, 1);
        _tier.Name = "TierSlider";
        _description = UiStyle.CreateLabel(string.Empty, 17, UiStyle.Text, HorizontalAlignment.Center);
        _description.CustomMinimumSize = new Vector2(0, 52);
        _tier.ValueChanged += _ => Describe();
        content.AddChild(_tier);
        content.AddChild(_description);
        Describe();

        var start = UiStyle.CreateButton("START PRACTICE");
        start.Pressed += () => Launch(RunSetup.Practice((int)_tier.Value));
        content.AddChild(start);
        var tutorial = UiStyle.CreateButton("REPLAY TUTORIAL");
        tutorial.Pressed += () => Launch(RunSetup.Tutorial());
        content.AddChild(tutorial);
        var back = UiStyle.CreateButton("BACK");
        back.Pressed += () => Closed?.Invoke();
        content.AddChild(back);
        _tier.GrabFocus();
    }

    private void Describe()
    {
        var tier = (int)_tier.Value;
        var data = _config.Tiers[Math.Min(tier, _config.Tiers.Count) - 1];
        var types = string.Join(", ", data.Unlocks);
        var enemies = string.Join(", ", data.EnemyTypes);
        var warden = _config.WardenEveryTiers > 0 && tier % _config.WardenEveryTiers == 0 ? " + the Warden" : string.Empty;
        _description.Text = $"TIER {tier}\n{types}  ·  {enemies}{warden}";
    }

    private void Launch(RunSetup setup)
    {
        var assist = GetNode<SettingsService>("/root/Settings").CurrentSettings.AssistMode;
        GetNode<GameState>("/root/GameState").Setup = setup.WithAssist(assist);
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("res://scenes/game/Game.tscn");
    }
}
