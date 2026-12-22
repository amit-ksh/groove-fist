using System;
using Godot;
using RoninRumble.Combos;

namespace RoninRumble.Inputs;

public partial class InputBuffer : Node
{
    private static readonly (StringName Action, GameKey Key)[] ActionBindings =
    {
        (new StringName("dir_up"), GameKey.Up),
        (new StringName("dir_down"), GameKey.Down),
        (new StringName("dir_left"), GameKey.Left),
        (new StringName("dir_right"), GameKey.Right),
        (new StringName("act_a"), GameKey.A),
        (new StringName("act_b"), GameKey.B),
        (new StringName("act_c"), GameKey.C),
        (new StringName("act_d"), GameKey.D)
    };

    private readonly InputFrameBuffer _buffer = new();

    public event Action<InputFrame>? FrameEmitted
    {
        add => _buffer.FrameEmitted += value;
        remove => _buffer.FrameEmitted -= value;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Echo: true })
        {
            return;
        }

        var now = GetRealTimeSeconds();
        foreach (var binding in ActionBindings)
        {
            if (@event.IsAction(binding.Action))
            {
                var isPressed = Input.IsActionPressed(binding.Action);
                _buffer.SetKeyState(binding.Key, isPressed, now);
            }
        }
    }

    public override void _Process(double delta)
    {
        _buffer.Tick(GetRealTimeSeconds());
    }

    public override void _Notification(int what)
    {
        if (what != NotificationUnpaused)
        {
            return;
        }

        var now = GetRealTimeSeconds();
        foreach (var binding in ActionBindings)
        {
            if (!Input.IsActionPressed(binding.Action))
            {
                _buffer.SetKeyState(binding.Key, false, now);
            }
        }
    }

    public bool TryDequeue(double now, out InputFrame frame) => _buffer.TryDequeue(now, out frame);

    public bool IsDown(GameKey key) => _buffer.IsDown(key);

    private static double GetRealTimeSeconds() => Time.GetTicksUsec() / 1_000_000.0;
}