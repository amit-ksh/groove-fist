using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

/// <summary>
/// GDD 13.2: the first time a diagonal enemy walks in, name the two keys that strike it, once (remembered in the
/// save under the flag the old lock-on hint used). Checks twice a second rather than every frame.
/// </summary>
public partial class HintDirector : Node
{
    private const double CheckSeconds = 0.5;
    private const double HintSeconds = 4;

    private EnemySpawner _spawner = null!;
    private HudController _hud = null!;
    private SaveSystem _save = null!;
    private double _untilCheck;

    public override void _Ready()
    {
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _hud = GetNode<HudController>("%Hud");
        _save = GetNode<SaveSystem>("/root/SaveSystem");
        SetProcess(!_save.TargetHintShown && GetNode<GameState>("/root/GameState").Setup.Mode != GameMode.Tutorial);
    }

    public override async void _Process(double delta)
    {
        if ((_untilCheck -= delta) > 0d)
        {
            return;
        }

        _untilCheck = CheckSeconds;
        if (FirstDiagonal() is not { } lane)
        {
            return;
        }

        SetProcess(false);
        _save.MarkTargetHintShown();
        var glyphs = GetNode<RoninRumble.Inputs.DeviceGlyphService>("/root/DeviceGlyphs");
        var keys = Lanes.Keys(lane);
        string Name(RoninRumble.Inputs.GameKey key) => $"{KeyPalette.Get(key).Symbol} ({glyphs.LabelFor(ActionFor(key))})";
        _hud.ShowHint($"From a corner? Press both keys together: {Name(keys[0])} + {Name(keys[1])}");
        await ToSignal(GetTree().CreateTimer(HintSeconds), SceneTreeTimer.SignalName.Timeout);
        _hud.HideHint();
    }

    private int? FirstDiagonal()
    {
        foreach (var enemy in _spawner.ActiveEnemies)
        {
            if (enemy.IsActive && !enemy.IsDecoy && Lanes.IsDiagonal(enemy.Lane))
            {
                return enemy.Lane;
            }
        }

        return null;
    }

    private static string ActionFor(RoninRumble.Inputs.GameKey key) => key switch
    {
        RoninRumble.Inputs.GameKey.Up => "dir_up",
        RoninRumble.Inputs.GameKey.Down => "dir_down",
        RoninRumble.Inputs.GameKey.Left => "dir_left",
        _ => "dir_right"
    };
}