using System;
using Godot;
using PulseRonin.Core;

namespace PulseRonin.Ui;

public partial class SettingsPanel : Control
{
    private SettingsService _settingsService = null!;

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

        var panel = UiStyle.CreatePanel(new Vector2(560, 440));
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 32);
        margin.AddThemeConstantOverride("margin_top", 24);
        margin.AddThemeConstantOverride("margin_right", 32);
        margin.AddThemeConstantOverride("margin_bottom", 24);
        panel.AddChild(margin);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        margin.AddChild(content);
        content.AddChild(UiStyle.CreateLabel("SETTINGS", 32, UiStyle.Accent, HorizontalAlignment.Center));
        content.AddChild(UiStyle.CreateLabel("Adjust the master mix and its music and effects buses.", 16, UiStyle.MutedText, HorizontalAlignment.Center));

        var masterSlider = AddVolumeControl(content, "Master", "Master", _settingsService.CurrentSettings.MasterVolume);
        AddVolumeControl(content, "Music", "Music", _settingsService.CurrentSettings.MusicVolume);
        AddVolumeControl(content, "SFX", "SFX", _settingsService.CurrentSettings.SfxVolume);

        var backButton = UiStyle.CreateButton("BACK");
        backButton.Pressed += RequestClose;
        content.AddChild(backButton);
        masterSlider.GrabFocus();
    }

    private HSlider AddVolumeControl(VBoxContainer content, string labelText, string busName, double initialValue)
    {
        var label = UiStyle.CreateLabel($"{labelText}  {initialValue:P0}", 17, UiStyle.Text);
        content.AddChild(label);

        var slider = new HSlider
        {
            Name = $"{busName}VolumeSlider",
            MinValue = 0d,
            MaxValue = 1d,
            Step = 0.01d,
            Value = initialValue,
            CustomMinimumSize = new Vector2(0, 28),
            FocusMode = Control.FocusModeEnum.All
        };
        slider.ValueChanged += value =>
        {
            _settingsService.SetVolume(busName, value);
            label.Text = $"{labelText}  {value:P0}";
        };
        content.AddChild(slider);
        return slider;
    }

    public void Close()
    {
        _settingsService.Save();
        Closed?.Invoke();
    }

    private void RequestClose() => Close();
}