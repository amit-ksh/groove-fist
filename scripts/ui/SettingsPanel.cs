using System;
using Godot;
using RoninRumble.Core;

namespace RoninRumble.Ui;

/// <summary>Audio, accessibility (GDD 14) and a Controls sub-panel. Every exit goes through <see cref="Close"/>, which saves.</summary>
public partial class SettingsPanel : Control
{
    private SettingsService _settingsService = null!;
    private ControlsPanel? _controls;
    private Control _content = null!;
    private Button _controlsButton = null!;

    public event Action? Closed;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _settingsService = GetNode<SettingsService>("/root/Settings");
        AddChild(UiStyle.CreateDimmer());

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = UiStyle.CreatePanel(new Vector2(880, 0));
        center.AddChild(panel);
        _content = panel;

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 32);
        margin.AddThemeConstantOverride("margin_top", 24);
        margin.AddThemeConstantOverride("margin_right", 32);
        margin.AddThemeConstantOverride("margin_bottom", 24);
        panel.AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 16);
        margin.AddChild(content);
        content.AddChild(UiStyle.CreateLabel("SETTINGS", 32, UiStyle.Accent, HorizontalAlignment.Center));

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 40);
        content.AddChild(columns);
        var audio = Column(columns, "AUDIO");
        var current = _settingsService.CurrentSettings;
        var masterSlider = AddVolumeControl(audio, "Master", "Master", current.MasterVolume);
        AddVolumeControl(audio, "Music", "Music", current.MusicVolume);
        AddVolumeControl(audio, "SFX", "SFX", current.SfxVolume);

        var access = Column(columns, "ACCESSIBILITY");
        AddSlider(access, "Screen shake", current.ShakeScale, value => _settingsService.CurrentSettings with { ShakeScale = value });
        AddToggle(access, "Reduce flashes", current.ReduceFlashes, on => _settingsService.CurrentSettings with { ReduceFlashes = on });
        AddGlyphSize(access, current.GlyphSize);
        AddToggle(access, "High-contrast tags", current.HighContrast, on => _settingsService.CurrentSettings with { HighContrast = on });
        AddToggle(access, "Assist mode (slower, unranked)", current.AssistMode, on => _settingsService.CurrentSettings with { AssistMode = on });

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 16);
        content.AddChild(buttons);
        _controlsButton = UiStyle.CreateButton("CONTROLS");
        _controlsButton.CustomMinimumSize = new Vector2(260, 52);
        _controlsButton.Pressed += OpenControls;
        buttons.AddChild(_controlsButton);
        var backButton = UiStyle.CreateButton("BACK");
        backButton.CustomMinimumSize = new Vector2(260, 52);
        backButton.Pressed += Close;
        buttons.AddChild(backButton);
        masterSlider.GrabFocus();
    }

    public void Close()
    {
        if (_controls is not null)
        {
            CloseControls();
            return;
        }

        _settingsService.Save();
        Closed?.Invoke();
    }

    private static VBoxContainer Column(HBoxContainer columns, string title)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 10);
        columns.AddChild(column);
        column.AddChild(UiStyle.CreateLabel(title, 20, UiStyle.MutedText));
        return column;
    }

    private HSlider AddVolumeControl(VBoxContainer content, string labelText, string busName, double initialValue)
    {
        var label = UiStyle.CreateLabel($"{labelText}  {initialValue:P0}", 17, UiStyle.Text);
        content.AddChild(label);
        var slider = UiStyle.CreateSlider(0d, 1d, 0.01d, initialValue);
        slider.Name = $"{busName}VolumeSlider";
        slider.ValueChanged += value =>
        {
            _settingsService.SetVolume(busName, value);
            label.Text = $"{labelText}  {value:P0}";
        };
        content.AddChild(slider);
        return slider;
    }

    private void AddSlider(VBoxContainer content, string labelText, double initialValue, Func<double, GameSettings> change)
    {
        var label = UiStyle.CreateLabel($"{labelText}  {initialValue:P0}", 17, UiStyle.Text);
        content.AddChild(label);
        var slider = UiStyle.CreateSlider(0d, 1d, 0.05d, initialValue);
        slider.Name = labelText.Replace(" ", string.Empty, StringComparison.Ordinal) + "Slider";
        slider.ValueChanged += value =>
        {
            _settingsService.Update(change(value));
            label.Text = $"{labelText}  {value:P0}";
        };
        content.AddChild(slider);
    }

    private void AddToggle(VBoxContainer content, string text, bool initialValue, Func<bool, GameSettings> change)
    {
        var toggle = UiStyle.CreateToggle(text, initialValue);
        toggle.Toggled += on => _settingsService.Update(change(on));
        content.AddChild(toggle);
    }

    /// <summary>
    /// S/M/L as exclusive toggle buttons. Exclusivity is handled here rather than by a C#-created ButtonGroup,
    /// whose wrapper Godot 4.3 can finalise after the engine has already freed it (a fatal crash on close).
    /// </summary>
    private void AddGlyphSize(VBoxContainer content, GlyphSize initial)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var label = UiStyle.CreateLabel("Glyph size", 17, UiStyle.Text);
        label.AutowrapMode = TextServer.AutowrapMode.Off;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);
        var buttons = new Button[3];
        foreach (var size in Enum.GetValues<GlyphSize>())
        {
            var button = UiStyle.CreateButton(size.ToString()[..1]);
            button.Name = $"Glyph{size}";
            button.CustomMinimumSize = new Vector2(56, 38);
            button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            button.ToggleMode = true;
            button.ButtonPressed = size == initial;
            button.Pressed += () =>
            {
                foreach (var other in buttons)
                {
                    other.SetPressedNoSignal(other == button);
                }

                _settingsService.Update(_settingsService.CurrentSettings with { GlyphSize = size });
            };
            buttons[(int)size] = button;
            row.AddChild(button);
        }

        content.AddChild(row);
    }

    private void OpenControls()
    {
        _controls = new ControlsPanel { Name = "ControlsPanel" };
        _controls.Closed += CloseControls;
        _content.Hide();
        AddChild(_controls);
    }

    private void CloseControls()
    {
        _controls?.QueueFree();
        _controls = null;
        _content.Show();
        _controlsButton.GrabFocus();
    }
}
