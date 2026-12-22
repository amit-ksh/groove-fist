using System;
using Godot;
using RoninRumble.Core;
using RoninRumble.Inputs;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

public partial class KeyLegend : RichTextLabel
{
    private static readonly string[] Actions = { "dir_up", "dir_down", "dir_left", "dir_right" };

    private DeviceGlyphService _glyphs = null!;
    private SettingsService _settings = null!;

    public override void _Ready()
    {
        FitContent = true;
        ScrollActive = false;
        _glyphs = GetNode<DeviceGlyphService>("/root/DeviceGlyphs");
        _settings = GetNode<SettingsService>("/root/Settings");
        _glyphs.DeviceChanged += OnDeviceChanged;
        _settings.Changed += OnSettingsChanged;
        Rebuild();
    }

    public override void _ExitTree()
    {
        _glyphs.DeviceChanged -= OnDeviceChanged;
        _settings.Changed -= OnSettingsChanged;
    }

    private void OnDeviceChanged(InputDevice device) => Rebuild();

    private void OnSettingsChanged(GameSettings settings) => Rebuild();

    /// <summary>Each arrow in its lane colour with its key (the D-pad on a gamepad), then how diagonals work.</summary>
    private void Rebuild()
    {
        Clear();
        var keys = Enum.GetValues<GameKey>();
        var pad = _glyphs.Device == InputDevice.Gamepad;
        for (var index = 0; index < keys.Length; index++)
        {
            if (index > 0 && !pad)
            {
                AddText("    ");
            }

            var appearance = KeyPalette.Get(keys[index]);
            PushColor(new Color(appearance.Red, appearance.Green, appearance.Blue));
            AddText(appearance.Symbol);
            Pop();
            if (!pad)
            {
                AddText(" ");
                PushColor(new Color(0.97f, 0.94f, 0.97f));
                AddText(_glyphs.LabelFor(Actions[index]));
                Pop();
            }
        }

        PushColor(new Color(0.97f, 0.94f, 0.97f));
        AddText(pad ? " D-PAD    two together = diagonal" : "    two together = diagonal");
        Pop();
    }
}