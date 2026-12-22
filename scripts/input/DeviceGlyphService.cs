using System;
using Godot;
using RoninRumble.Core;

namespace RoninRumble.Inputs;

/// <summary>
/// Autoload that follows the device the player last used and names each action's control on it, so the legend
/// and prompts read "J" / "SPACE" on a keyboard and "X" / "LB" on a pad. Keyboard names honour rebinds and layout.
/// </summary>
public partial class DeviceGlyphService : Node
{
    private const float StickThreshold = 0.5f;

    // Godot marks non-printing keys (Space excepted) with this bit; printable keys are their Unicode code point.
    private const long SpecialKeyFlag = 1L << 22;

    public event Action<InputDevice>? DeviceChanged;

    public InputDevice Device { get; private set; } = InputDevice.Keyboard;

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    public override void _Input(InputEvent inputEvent)
    {
        var device = inputEvent switch
        {
            InputEventJoypadButton => InputDevice.Gamepad,
            InputEventJoypadMotion motion when Mathf.Abs(motion.AxisValue) > StickThreshold => InputDevice.Gamepad,
            InputEventKey or InputEventMouseButton => InputDevice.Keyboard,
            _ => Device
        };
        if (device != Device)
        {
            Device = device;
            DeviceChanged?.Invoke(device);
        }
    }

    /// <summary>The control for an action on the current device, e.g. "SPACE" or "LB".</summary>
    public string LabelFor(string action) => Device == InputDevice.Gamepad ? PadLabel(action) : KeyLabel(action);

    private string KeyLabel(string action)
    {
        var physical = GetNode<SettingsService>("/root/Settings").KeyFor(action);
        return physical == Key.None ? action.ToUpperInvariant() : KeyName(physical);
    }

    /// <summary>A physical key as the player's layout prints it: "J", ";", "SPACE", "TAB".</summary>
    public string KeyName(Key physical)
    {
        // Physical positions, named for the player's layout (AZERTY shows M where QWERTY shows ;).
        var label = DisplayServer.GetName() == "headless" ? physical : DisplayServer.KeyboardGetLabelFromPhysical(physical);
        var code = (long)label;
        if (code > ' ' && (code & SpecialKeyFlag) == 0)
        {
            return char.ConvertFromUtf32((int)code).ToUpperInvariant();
        }

        var name = OS.GetKeycodeString(label).ToUpperInvariant();
        return name.Length == 0 ? physical.ToString().ToUpperInvariant() : name;
    }

    private static string PadLabel(string action)
    {
        foreach (var inputEvent in InputMap.ActionGetEvents(action))
        {
            if (inputEvent is InputEventJoypadButton button)
            {
                return ButtonName(button.ButtonIndex);
            }
        }

        return action.StartsWith("dir_", StringComparison.Ordinal) ? "D-PAD" : action.ToUpperInvariant();
    }

    /// <summary>Xbox-style names, which GDD 4.1 uses for its gamepad column.</summary>
    private static string ButtonName(JoyButton button) => button switch
    {
        JoyButton.A => "A",
        JoyButton.B => "B",
        JoyButton.X => "X",
        JoyButton.Y => "Y",
        JoyButton.LeftShoulder => "LB",
        JoyButton.RightShoulder => "RB",
        JoyButton.Back => "VIEW",
        JoyButton.Start => "MENU",
        JoyButton.DpadUp => "D-PAD ↑",
        JoyButton.DpadDown => "D-PAD ↓",
        JoyButton.DpadLeft => "D-PAD ←",
        JoyButton.DpadRight => "D-PAD →",
        _ => button.ToString().ToUpperInvariant()
    };
}
