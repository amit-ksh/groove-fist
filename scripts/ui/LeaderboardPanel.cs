using System;
using System.Collections.Generic;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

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

        var panel = UiStyle.CreatePanel(new Vector2(760, 0));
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
        var save = GetNode<SaveSystem>("/root/SaveSystem");
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 36);
        content.AddChild(columns);
        AddBoard(columns, "LOCAL TOP 10", save.HighScores);
        AddBoard(columns, $"DAILY {DailySeed.Key(SaveSystem.UtcToday)}", save.DailyScores(SaveSystem.UtcToday));

        var backButton = UiStyle.CreateButton("BACK");
        backButton.Pressed += () => Closed?.Invoke();
        content.AddChild(backButton);
        backButton.GrabFocus();
    }

    private static void AddBoard(HBoxContainer columns, string title, IReadOnlyList<LeaderboardEntry> scores)
    {
        var board = new VBoxContainer { CustomMinimumSize = new Vector2(330, 0) };
        board.AddThemeConstantOverride("separation", 10);
        columns.AddChild(board);
        board.AddChild(UiStyle.CreateLabel(title, 26, UiStyle.Accent, HorizontalAlignment.Center));
        if (scores.Count == 0)
        {
            board.AddChild(UiStyle.CreateLabel("No saved scores yet.", 17, UiStyle.MutedText, HorizontalAlignment.Center));
            return;
        }

        for (var index = 0; index < scores.Count; index++)
        {
            var entry = scores[index];
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 12);
            var rank = UiStyle.CreateLabel($"{index + 1,2}.", 17, UiStyle.MutedText);
            rank.CustomMinimumSize = new Vector2(42, 0);
            row.AddChild(rank);
            var name = UiStyle.CreateLabel(entry.Name, 17, UiStyle.Text);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(name);
            row.AddChild(UiStyle.CreateLabel($"{entry.Score:N0}  {RunClock.Format(entry.SurvivedSeconds, true)}", 17, UiStyle.Text, HorizontalAlignment.Right));
            board.AddChild(row);
        }
    }
}
