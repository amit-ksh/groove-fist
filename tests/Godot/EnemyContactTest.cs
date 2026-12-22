using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Core;
using RoninRumble.Gameplay;

namespace RoninRumble.Tests;

public partial class EnemyContactTest : Node
{
    // Wave 1: the first Punk sets out at about 1.9 s and reaches the ring 8 beats later; the next reuses it.
    private const double TimeoutSeconds = 16d;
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
            // An unstruck enemy strikes once the late window closes, just inside the ring.
            if (enemy.GlobalPosition.DistanceTo(player.GlobalPosition) > EnemyController.RingRadius)
            {
                Fail("Contact occurred outside the hero's ring.");
            }

            // Only the first contact is checked: later ones can land inside its invulnerability second.
            contacted ??= enemy;
        };
        spawner.EnemyRemoved += enemy =>
        {
            if (enemy != contacted || returned is not null)
            {
                return;
            }

            if (enemy.IsActive || enemy.Visible)
            {
                Fail("Contact should return the enemy to the pool, hidden.");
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
            if (!enemy.IsActive || !enemy.Visible)
            {
                Fail("Spawned enemies must be live and visible.");
            }
            else if (enemy == returned)
            {
                Finish(0, "PASS: enemy contact at the ring, life loss and pooled reuse.");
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