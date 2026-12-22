using Godot;
using PulseRonin.Gameplay;

namespace PulseRonin.Tests;

public partial class EnemyContactTest : Node
{
    private const double TimeoutSeconds = 12d;
    private const float ContactRadius = 0.95f;

    public override void _Ready()
    {
        var spawner = GetNode<EnemySpawner>("Game/EnemySpawner");
        var game = GetNode<GameController>("Game/GameController");
        var player = GetNode<Node3D>("Game/Player");
        var damage = GetNode<Control>("Game/DamageLayer/Damage");
        var slash = GetNode<AudioStreamPlayer>("Game/CombatFeedback/Slash");
        EnemyController? contacted = null;
        EnemyController? returned = null;

        GetTree().CreateTimer(TimeoutSeconds).Timeout += () => Fail("No contact and reuse in tier one.");
        spawner.EnemyDefeated += _ => Fail("Contact must not count as a defeat.");
        spawner.EnemyContacted += enemy =>
        {
            if (enemy.GlobalPosition.DistanceTo(player.GlobalPosition) > ContactRadius)
            {
                Fail("Contact occurred outside the hero's contact radius.");
            }

            contacted = enemy;
        };
        spawner.EnemyRemoved += enemy =>
        {
            if (enemy != contacted || enemy.IsActive || enemy.CollisionLayer != 0 || enemy.CollisionMask != 0)
            {
                Fail("Contact should return the enemy to the pool with collisions disabled.");
            }
            else if (game.LivesRemaining != 2)
            {
                Fail("First contact should cost exactly one life.");
            }
            else if (!damage.Visible || slash.Playing || Engine.TimeScale != 1d)
            {
                Fail("Contact must flash damage, not play slash or slow time.");
            }

            returned = enemy;
        };
        spawner.EnemySpawned += enemy =>
        {
            if (!enemy.IsActive || enemy.CollisionLayer == 0 || enemy.CollisionMask == 0)
            {
                Fail("Spawned enemies must participate in collisions.");
            }
            else if (damage.Visible)
            {
                Fail("Damage flash persisted until the next spawn.");
            }
            else if (enemy == returned)
            {
                GD.Print("PASS: enemy contact, life loss and pooled collision restoration.");
                GetTree().Quit();
            }
        };
    }

    private void Fail(string reason)
    {
        GD.PushError(reason);
        GetTree().Quit(1);
    }
}