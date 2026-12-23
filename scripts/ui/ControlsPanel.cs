using System;
using System.Collections.Generic;
using Godot;
using GrooveFist.Core;

namespace GrooveFist.Ui;

/// <summary>
/// GDD 4.1: rebind the keyboard. Choose an action, then press the new key. A key already in use swaps with it;
/// Escape cancels a pending rebind. Gamepad buttons and the arrow-key alternates stay as shipped.
/// </summary>
public partial class ControlsPanel : Control
{
    private static readonly (string Action, string Label)[] Rows =
    {
        ("dir_up", "Up"), ("dir_down", "Down"), ("dir_left", "Left"), ("dir_right", "Right"),
        ("act_a", "Action ○"), ("act_b", "Action △"), ("act_c", "Action □"), ("act_d", "Action ◇"),
        ("lock_on", "Lock-on"), ("overdrive", "Overdrive"), ("pause", "Pause"), ("retry", "Retry")
    };

    private readonly Dictionary<string, Button> _buttons = new();
    private SettingsService _settings = null!;
    private string? _capturing;
    private Label _status = null!;

    public event Action? Closed;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _settings = GetNode<SettingsService>("/root/Settings");
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var panel = UiStyle.CreatePanel(new Vector2(860, 0));
        center.AddChild(panel);
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 32);
        margin.AddThemeConstantOverride("margin_top", 20);
        margin.AddThemeConstantOverride("margin_right", 32);
        margin.AddThemeConstantOverride("margin_bottom", 20);
        panel.AddChild(margin);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        margin.AddChild(content);
        content.AddChild(UiStyle.CreateLabel("CONTROLS", 30, UiStyle.Accent, HorizontalAlignment.Center));

        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 16);
        grid.AddThemeConstantOverride("v_separation", 6);
        content.AddChild(grid);
        Button? first = null;
        foreach (var (action, label) in Rows)
        {
            var name = UiStyle.CreateLabel(label, 17, UiStyle.MutedText);
            name.CustomMinimumSize = new Vector2(176, 0);
            name.AutowrapMode = TextServer.AutowrapMode.Off;
            grid.AddChild(name);
            var button = UiStyle.CreateButton(string.Empty);
            button.Name = $"Bind_{action}";
            button.CustomMinimumSize = new Vector2(170, 40);
            // Key names (ESCAPE, ;) read best upright in the body face, like the legend and the tags.
            button.RemoveThemeFontOverride("font");
            button.AddThemeFontSizeOverride("font_size", 18);
            button.Pressed += () => BeginCapture(action);
            grid.AddChild(button);
            _buttons[action] = button;
            first ??= button;
        }

        _status = UiStyle.CreateLabel("Choose an action, then press its new key.", 16, UiStyle.MutedText, HorizontalAlignment.Center);
        content.AddChild(_status);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 16);
        content.AddChild(row);
        var reset = UiStyle.CreateButton("RESET DEFAULTS");
        reset.CustomMinimumSize = new Vector2(280, 52);
        reset.AddThemeFontSizeOverride("font_size", 22);
        reset.Pressed += () =>
        {
            _settings.ResetBindings();
            Refresh();
        };
        row.AddChild(reset);
        var back = UiStyle.CreateButton("BACK");
        back.CustomMinimumSize = new Vector2(280, 52);
        back.AddThemeFontSizeOverride("font_size", 22);
        back.Pressed += () => Closed?.Invoke();
        row.AddChild(back);
        Refresh();
        first?.GrabFocus();
    }

    /// <summary>Runs before the menus' unhandled-input handlers, so the captured key never also navigates.</summary>
    public override void _Input(InputEvent inputEvent)
    {
        if (_capturing is null || inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        var action = _capturing;
        _capturing = null;
        if (key.PhysicalKeycode == Key.Escape && action != "pause")
        {
            _status.Text = "Rebind cancelled.";
        }
        else
        {
            _settings.Rebind(action, key.PhysicalKeycode);
            _status.Text = $"{Label(action)} is now {KeyName(key.PhysicalKeycode)}.";
        }

        Refresh();
        _buttons[action].GrabFocus();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel") && _capturing is null)
        {
            GetViewport().SetInputAsHandled();
            UiStyle.PlayBack();
            Closed?.Invoke();
        }
    }

    private void BeginCapture(string action)
    {
        _capturing = action;
        _buttons[action].Text = "PRESS A KEY…";
        _status.Text = action == "pause" ? "Press the new Pause key." : "Press the new key (Escape cancels).";
    }

    private void Refresh()
    {
        foreach (var (action, button) in _buttons)
        {
            button.Text = KeyName(_settings.KeyFor(action));
        }
    }

    private static string Label(string action) => Array.Find(Rows, row => row.Action == action).Label;

    private string KeyName(Key physical) => GetNode<GrooveFist.Inputs.DeviceGlyphService>("/root/DeviceGlyphs").KeyName(physical);
}
