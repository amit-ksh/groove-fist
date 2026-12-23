using System;
using System.Collections.Generic;
using Godot;
using GrooveFist.Core;
using GrooveFist.Gameplay.Core;

namespace GrooveFist.Ui;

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

        var panel = UiStyle.CreatePanel(new Vector2(480, 0));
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
        AddBoard(content, "LOCAL TOP 10", save.HighScores);

        var backButton = UiStyle.CreateButton("BACK");
        backButton.Pressed += () => Closed?.Invoke();
        content.AddChild(backButton);
        backButton.GrabFocus();
    }

    private static void AddBoard(VBoxContainer content, string title, IReadOnlyList<LeaderboardEntry> scores)
    {
        var board = new VBoxContainer();
        board.AddThemeConstantOverride("separation", 10);
        content.AddChild(board);
        board.AddChild(UiStyle.CreateLabel(title, 32, UiStyle.Accent, HorizontalAlignment.Center));
        if (scores.Count == 0)
        {
            board.AddChild(UiStyle.CreateLabel("No saved scores yet.", 17, UiStyle.MutedText, HorizontalAlignment.Center));
            return;
        }

        for (var index = 0; index < scores.Count; index++)
        {
            var entry = scores[index];
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 16);
            row.AddChild(Cell($"{index + 1}.", 36, UiStyle.MutedText, HorizontalAlignment.Right));
            var name = Cell(entry.Name, 0, index == 0 ? UiStyle.Accent : UiStyle.Text, HorizontalAlignment.Left);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(name);
            row.AddChild(Cell(entry.Score.ToString("N0"), 110, index == 0 ? UiStyle.Accent : UiStyle.Text, HorizontalAlignment.Right));
            row.AddChild(Cell(RunClock.Format(entry.SurvivedSeconds, true), 56, UiStyle.Cyan, HorizontalAlignment.Right));
            board.AddChild(row);
        }
    }

    /// <summary>One table cell: never wraps (a wrapping label in a row can be squeezed to one character wide).</summary>
    private static Label Cell(string text, float width, Color color, HorizontalAlignment alignment)
    {
        var label = UiStyle.CreateLabel(text, 18, color, alignment);
        label.AutowrapMode = TextServer.AutowrapMode.Off;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.CustomMinimumSize = new Vector2(width, 0);
        return label;
    }
}
