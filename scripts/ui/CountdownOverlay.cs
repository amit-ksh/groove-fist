using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Core;
using RoninRumble.Gameplay;

namespace RoninRumble.Ui;

/// <summary>
/// GDD 12: runs started from the menu open with 3-2-1-GO. Spawning, the wave clock and the beat wait for it;
/// Retry skips it so a restart stays under a second. sfx_countdown beeps at 0, 1 and 2 s and gongs at 3 s.
/// </summary>
public partial class CountdownOverlay : Control
{
    private const double StepSeconds = 1d;
    private const double GoSeconds = 0.6;

    private static readonly string[] Steps = { "3", "2", "1", "GO!" };

    private Label _label = null!;

    public bool IsRunning { get; private set; }

    public override async void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _label = UiStyle.CreateLabel(string.Empty, 96, UiStyle.Text, HorizontalAlignment.Center);
        _label.AddThemeColorOverride("font_outline_color", new Color("0a0814"));
        _label.AddThemeConstantOverride("outline_size", 14);
        _label.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        _label.OffsetTop = 120f;
        _label.OffsetBottom = 240f;
        _label.OffsetLeft = -200f;
        _label.OffsetRight = 200f;
        AddChild(_label);
        Hide();

        if (!GetNode<GameState>("/root/GameState").Setup.Countdown)
        {
            return;
        }

        var spawner = GetNode<EnemySpawner>("%EnemySpawner");
        var director = GetNode<DifficultyDirector>("%DifficultyDirector");
        var heldBefore = director.Held;
        IsRunning = true;
        var conductor = GetNode<RoninRumble.Gameplay.RhythmConductor>("%Conductor");
        spawner.SetSpawningEnabled(false);
        director.Held = true;
        conductor.Running = false;
        Show();
        GetNode<SfxPlayer>("/root/SfxPlayer").Play(SfxId.Countdown);
        for (var step = 0; step < Steps.Length; step++)
        {
            _label.Text = Steps[step];
            _label.AddThemeColorOverride("font_color", step == Steps.Length - 1 ? UiStyle.Accent : UiStyle.Text);
            await ToSignal(GetTree().CreateTimer(step == Steps.Length - 1 ? GoSeconds : StepSeconds), SceneTreeTimer.SignalName.Timeout);
            if (step == Steps.Length - 2)
            {
                spawner.SetSpawningEnabled(true);
                director.Held = heldBefore;
                conductor.Running = true;
            }
        }

        Hide();
        IsRunning = false;
    }
}
