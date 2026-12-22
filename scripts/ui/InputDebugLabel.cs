using System.Collections.Generic;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Ui;

/// <summary>
/// TECH_DESIGN 12 debug overlay, debug builds only and hidden until F1: FPS, run time, seed, render scale, held keys and
/// recent input frames. F3 toggles god mode (no life loss). Release builds remove it entirely.
/// </summary>
public partial class InputDebugLabel : Label
{
    private const int MaxVisibleFrames = 8;
    private const double HeaderSeconds = 0.25;

    private double _untilHeader;
    private string _header = string.Empty;

    private readonly Dictionary<GameKey, string> _keyLabels = new();
    private readonly List<string> _frameLines = new();
    private InputBuffer _inputBuffer = null!;
    private string _heldText = string.Empty;
    private int _frameNumber;

    public override void _Ready()
    {
        if (!OS.IsDebugBuild())
        {
            QueueFree();
            return;
        }

        Hide();
        SetProcess(false);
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

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        if (key.Keycode == Key.F1)
        {
            Visible = !Visible;
            SetProcess(Visible);
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.F3)
        {
            var lives = GetNode<RoninRumble.Gameplay.LivesManager>("%LivesManager");
            lives.Enabled = !lives.Enabled;
            GetNode<HudController>("%Hud").ShowHint(lives.Enabled ? "GOD MODE OFF" : "GOD MODE ON (debug)");
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if ((_untilHeader -= delta) <= 0d)
        {
            _untilHeader = HeaderSeconds;
            var director = GetNode<RoninRumble.Gameplay.DifficultyDirector>("%DifficultyDirector");
            var state = GetNode<RoninRumble.Core.GameState>("/root/GameState");
            _header = $"FPS {Engine.GetFramesPerSecond():0}  T {RunClock.Format(director.Elapsed)}  SEED {state.Seed}  " +
                      $"3D {GetViewport().Scaling3DScale:0.0}  {state.Setup.Mode}";
            UpdateText();
        }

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
            ? $"{_header}\n{_heldText}"
            : $"{_header}\n{string.Join("\n", _frameLines)}\n{_heldText}";
    }
}