using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Core;
using RoninRumble.Gameplay;

namespace RoninRumble.Tests;

public partial class EnemyContactTest : Node
{
    // Wave 1: spawn at 2.5 s, contact after 6 s / 0.85 (the targeted enemy walks at 85%), respawn 2.5 s later.
    private const double TimeoutSeconds = 16d;
    private const float ContactRadius = 0.95f;
    private bool _finished;

    public override void _Ready()
    {
        var spawner = GetNode<EnemySpawner>("Game/EnemySpawner");
        var game = GetNode<GameController>("Game/GameController");
        var player = GetNode<Node3D>("Game/Player");
        var damage = GetNode<Control>("Game/DamageLayer/Damage");
        var sfx = GetNode<SfxPlayer>("/root/SfxPlayer");
        EnemyController? contacted = null;
        EnemyController? returned = null;

        GetTree().CreateTimer(TimeoutSeconds).Timeout += () => Fail("No contact and reuse in wave one.");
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
            else if (!damage.Visible || sfx.CountPlaying(SfxId.SlashLight) > 0 || Engine.TimeScale != 1d)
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
                Finish(0, "PASS: enemy contact, life loss and pooled collision restoration.");
            }
        };
    }

    private void Fail(string reason) => Finish(1, reason);

    /// <summary>Reports once; the graceful quit takes a few frames in which later events must not report again.</summary>
    private void Finish(int exitCode, string message)
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        if (exitCode == 0)
        {
            GD.Print(message);
        }
        else
        {
            GD.PushError(message);
        }

        GetNode<GameState>("/root/GameState").Quit(exitCode);
    }
}