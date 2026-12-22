using System;
using Godot;
using PulseRonin.Core;

namespace PulseRonin.Ui;

public partial class LeaderboardPanel : Control
{
    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(UiStyle.CreateDimmer());

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = UiStyle.CreatePanel(new Vector2(560, 600));
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 32);
        margin.AddThemeConstantOverride("margin_top", 24);
        margin.AddThemeConstantOverride("margin_right", 32);
        margin.AddThemeConstantOverride("margin_bottom", 24);
        panel.AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 12);
        margin.AddChild(content);
        content.AddChild(UiStyle.CreateLabel("LOCAL TOP 10", 32, UiStyle.Accent, HorizontalAlignment.Center));

        var scores = GetNode<SaveSystem>("/root/SaveSystem").HighScores;
        if (scores.Count == 0)
        {
            content.AddChild(UiStyle.CreateLabel("No saved scores yet.", 18, UiStyle.MutedText, HorizontalAlignment.Center));
        }
        else
        {
            for (var index = 0; index < scores.Count; index++)
            {
                var entry = scores[index];
                var row = new HBoxContainer();
                row.AddThemeConstantOverride("separation", 12);
                var rank = UiStyle.CreateLabel($"{index + 1,2}.", 17, UiStyle.MutedText);
                rank.CustomMinimumSize = new Vector2(42, 0);
                row.AddChild(rank);

                var name = UiStyle.CreateLabel(entry.Name, 17, UiStyle.Text);
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                row.AddChild(name);
                row.AddChild(UiStyle.CreateLabel($"{entry.Score:N0}  T{entry.Tier}", 17, UiStyle.Text, HorizontalAlignment.Right));
                content.AddChild(row);
            }
        }

        var backButton = UiStyle.CreateButton("BACK");
        backButton.Pressed += () => Closed?.Invoke();
        content.AddChild(backButton);
        backButton.GrabFocus();
    }
}