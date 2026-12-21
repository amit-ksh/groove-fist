using System;
using System.Collections.Generic;
using PulseRonin.Combos;

namespace PulseRonin.Inputs;

public readonly struct InputFrame
{
    public InputFrame(IReadOnlyList<GameKey> pressed, IReadOnlyList<GameKey> released, double timestamp)
    {
        ArgumentNullException.ThrowIfNull(pressed);
        ArgumentNullException.ThrowIfNull(released);

        Pressed = pressed;
        Released = released;
        Timestamp = timestamp;
    }

    public IReadOnlyList<GameKey> Pressed { get; }
    public IReadOnlyList<GameKey> Released { get; }
    public double Timestamp { get; }
}