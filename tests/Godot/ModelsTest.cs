using System;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

public partial class ModelsTest : Node
{
    public override async void _Ready()
    {
        try
        {
            await CheckModels();
            GD.Print("PASS: enemy models, attire tint, walk cycle, pooled reuse and hero animation states.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CheckModels()
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 3;
        AddChild(game);
        var hero = game.GetNode<HeroAnimator>("Player");
        var run = GetNode<GameState>("/root/GameState").CurrentRun;
        await Frames(2);
        Check(hero.CurrentState == "Idle", $"Hero should idle, not {hero.CurrentState}.");

        var enemy = await NextEnemy(spawner);
        var model = enemy.GetNode<Node3D>("Model");
        Check(model.GetChildCount() == 1, "An enemy should hold exactly one model instance.");
        var walk = model.GetChild(0).GetNode<AnimationPlayer>("AnimationPlayer");
        Check(walk.IsPlaying() && walk.CurrentAnimation == "Walk", "Enemy is not walking.");
        Check(walk.GetAnimation("Walk").LoopMode == Animation.LoopModeEnum.Linear, "Walk must loop.");
        CheckAttire(enemy);
        Check(!Lanes.IsDiagonal(enemy.Lane), "Wave 1 sends straight lanes only.");
        Check(RhythmKit.Strike(game, enemy) == Judgment.Perfect, "An on-beat strike was not Perfect.");

        Check(run.Kills == 1, "Kill did not register.");
        Check(!walk.IsPlaying(), "A pooled enemy kept animating.");
        // Record the states the hero passes through: frame timing is unreliable under headless hit-stop.
        var sequence = await RecordStates(hero, 2d);
        // The strike starts on the same frame (HeroAnimator.Begin), so the recording opens in Dash.
        Check(sequence == "Dash>Slash>Idle", $"Kill should play Dash>Slash>Idle at once, got {sequence}.");

        var reused = await NextEnemy(spawner);
        Check(reused == enemy && model.GetChildCount() == 1, "Pool reuse must keep a single cached model.");
        Check(walk.IsPlaying(), "A reused enemy did not walk.");
        CheckAttire(reused);

        run.LoseLife();
        await Frames(1);
        Check(hero.CurrentState == "Hit", $"Life loss should play the hit, not {hero.CurrentState}.");
        run.LoseLife();
        run.LoseLife();
        Check(GetTree().Paused, "Game over should pause.");
        await Wait(0.2);
        Check(hero.CurrentState == "Death", $"Game over should play the death, not {hero.CurrentState}.");
        GetTree().Paused = false;
    }

    private async Task<string> RecordStates(HeroAnimator hero, double timeoutSeconds)
    {
        var sequence = hero.CurrentState;
        var last = sequence;
        var end = Time.GetTicksMsec() + (ulong)(timeoutSeconds * 1000);
        while (Time.GetTicksMsec() < end)
        {
            await Frames(1);
            if (hero.CurrentState != last)
            {
                last = hero.CurrentState;
                sequence += ">" + last;
                if (last == "Idle")
                {
                    break;
                }
            }
        }

        return sequence;
    }

    /// <summary>The jacket wears the lane's keys: one colour on both halves for a straight lane, two for a diagonal.</summary>
    private static void CheckAttire(EnemyController enemy)
    {
        var keys = Lanes.Keys(enemy.Lane);
        var mesh = (MeshInstance3D)enemy.GetNode("Model").FindChildren("*", nameof(MeshInstance3D), true, false)[0];
        var found = 0;
        for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
        {
            if (mesh.Mesh.SurfaceGetMaterial(surface).ResourceName.StartsWith("Attire", StringComparison.Ordinal))
            {
                var key = mesh.Mesh.SurfaceGetMaterial(surface).ResourceName == "AttireLeft" ? keys[0] : keys[^1];
                var appearance = KeyPalette.Get(key);
                var expected = new Color(appearance.Red, appearance.Green, appearance.Blue);
                var tint = (Color)((ShaderMaterial)mesh.GetSurfaceOverrideMaterial(surface)).GetShaderParameter("tint");
                Check(tint.IsEqualApprox(expected), $"Attire {tint} does not match key {key} ({expected}).");
                found++;
            }
        }

        Check(found == 2, $"Expected two attire surfaces, found {found}.");
    }

    private async Task<EnemyController> NextEnemy(EnemySpawner spawner)
    {
        while (spawner.ActiveEnemies.Count == 0)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return spawner.ActiveEnemies[0];
    }


    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private SignalAwaiter Wait(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds, true, false, true), SceneTreeTimer.SignalName.Timeout);

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}
