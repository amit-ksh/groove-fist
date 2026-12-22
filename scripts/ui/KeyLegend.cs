using System;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Inputs;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

public partial class KeyLegend : RichTextLabel
{
    private static readonly string[] Actions =
        { "dir_up", "dir_down", "dir_left", "dir_right", "act_a", "act_b", "act_c", "act_d" };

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

    /// <summary>Keyboard: every mark with its key. Gamepad: the four arrows share the D-pad, then the face buttons.</summary>
    private void Rebuild()
    {
        Clear();
        var keys = Enum.GetValues<GameKey>();
        var pad = _glyphs.Device == InputDevice.Gamepad;
        for (var index = 0; index < keys.Length; index++)
        {
            var direction = index < 4;
            if (index > 0 && !(pad && direction))
            {
                AddText("    ");
            }

            var appearance = KeyPalette.Get(keys[index]);
            PushColor(new Color(appearance.Red, appearance.Green, appearance.Blue));
            PushFontSize((int)(GetThemeFontSize("normal_font_size") * appearance.SymbolScale));
            AddText(appearance.Symbol);
            Pop();
            Pop();
            if (pad && direction && index < 3)
            {
                continue;
            }

            AddText(" ");
            PushColor(new Color(0.97f, 0.94f, 0.97f));
            AddText(pad && direction ? "D-PAD" : _glyphs.LabelFor(Actions[index]));
            Pop();
        }
    }
}
