using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

/// <summary>
/// GDD 13.2: the first time two enemies crowd together, explain lock-on once (remembered in the save).
/// Checks twice a second rather than every frame.
/// </summary>
public partial class HintDirector : Node
{
    private const float CrowdedDistance = 2.4f;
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
        if (!IsCrowded())
        {
            return;
        }

        SetProcess(false);
        _save.MarkTargetHintShown();
        var key = GetNode<RoninRumble.Inputs.DeviceGlyphService>("/root/DeviceGlyphs").LabelFor("lock_on");
        _hud.ShowHint($"Enemies bunched up? Press {key} to cycle targets clockwise.");
        await ToSignal(GetTree().CreateTimer(HintSeconds), SceneTreeTimer.SignalName.Timeout);
        _hud.HideHint();
    }

    private bool IsCrowded()
    {
        var enemies = _spawner.ActiveEnemies;
        for (var first = 0; first < enemies.Count; first++)
        {
            for (var second = first + 1; second < enemies.Count; second++)
            {
                if (!enemies[first].IsDecoy && !enemies[second].IsDecoy &&
                    enemies[first].GlobalPosition.DistanceTo(enemies[second].GlobalPosition) < CrowdedDistance)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
