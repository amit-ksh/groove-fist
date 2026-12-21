using System.Collections.Generic;
using Godot;
using PulseRonin.Combos;
using PulseRonin.Inputs;

namespace PulseRonin.Ui;

public partial class InputDebugLabel : Label
{
    private const int MaxVisibleFrames = 8;

    private readonly Dictionary<GameKey, string> _keyLabels = new();
    private readonly List<string> _frameLines = new();
    private InputBuffer _inputBuffer = null!;
    private string _heldText = string.Empty;
    private int _frameNumber;

    public override void _Ready()
    {
        _inputBuffer = GetNode<InputBuffer>("%InputBuffer");
        foreach (var key in System.Enum.GetValues<GameKey>())
        {
            _keyLabels[key] = GetPhysicalKeyLabel(key);
        }

        _inputBuffer.FrameEmitted += OnFrameEmitted;
        _heldText = GetHeldText();
        UpdateText();
    }

    public override void _ExitTree()
    {
        if (_inputBuffer is not null)
        {
            _inputBuffer.FrameEmitted -= OnFrameEmitted;
        }
    }

    public override void _Process(double delta)
    {
        var heldText = GetHeldText();
        if (heldText != _heldText)
        {
            _heldText = heldText;
            UpdateText();
        }
    }

    private void OnFrameEmitted(InputFrame frame)
    {
        if (frame.Pressed.Count == 0)
        {
            return;
        }

        var keys = string.Join("+", frame.Pressed);
        var labels = new List<string>(frame.Pressed.Count);
        foreach (var key in frame.Pressed)
        {
            labels.Add(_keyLabels[key]);
        }

        _frameLines.Insert(0, $"#{++_frameNumber} [{keys}] ({string.Join("+", labels)}) t={frame.Timestamp:F3}s");
        if (_frameLines.Count > MaxVisibleFrames)
        {
            _frameLines.RemoveAt(_frameLines.Count - 1);
        }

        UpdateText();
    }

    private string GetHeldText()
    {
        var heldKeys = new List<string>();
        foreach (var key in System.Enum.GetValues<GameKey>())
        {
            if (_inputBuffer.IsDown(key))
            {
                heldKeys.Add(_keyLabels[key]);
            }
        }

        return heldKeys.Count == 0 ? "held: none" : $"held: {string.Join("+", heldKeys)}";
    }

    private string GetPhysicalKeyLabel(GameKey key)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return key.ToString();
        }

        var action = key switch
        {
            GameKey.Up => new StringName("dir_up"),
            GameKey.Down => new StringName("dir_down"),
            GameKey.Left => new StringName("dir_left"),
            GameKey.Right => new StringName("dir_right"),
            GameKey.A => new StringName("act_a"),
            GameKey.B => new StringName("act_b"),
            GameKey.C => new StringName("act_c"),
            GameKey.D => new StringName("act_d"),
            _ => throw new System.ArgumentOutOfRangeException(nameof(key), key, null)
        };

        foreach (var inputEvent in InputMap.ActionGetEvents(action))
        {
            if (inputEvent is InputEventKey keyEvent)
            {
                return DisplayServer.KeyboardGetLabelFromPhysical(keyEvent.PhysicalKeycode).ToString();
            }
        }

        return key.ToString();
    }

    private void UpdateText()
    {
        Text = _frameLines.Count == 0
            ? _heldText
            : $"{string.Join("\n", _frameLines)}\n{_heldText}";
    }
}