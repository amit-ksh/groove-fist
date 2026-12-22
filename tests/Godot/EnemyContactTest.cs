using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

/// <summary>
/// An enemy that reaches the hero attacks: it stops and swings, can still be cut down during the wind-up, the blow
/// lands (one life) at the impact frame, and it leaves after the follow-through. The pooled enemy comes back with its
/// collisions restored. Opening: two Gremlins walk in from 1 s and reach the hero within about 8 s.
/// </summary>
public partial class EnemyContactTest : Node
{
    private const double TimeoutSeconds = 16d;
    private const float ContactRadius = 0.95f;
    private const double ImpactSeconds = 0.2d;

    public override async void _Ready()
    {
        try
        {
            await CheckContact();
            GD.Print("PASS: enemies attack on contact, the blow lands at impact, wind-up kills, pooled collision restore.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CheckContact()
    {
        var spawner = GetNode<EnemySpawner>("Game/EnemySpawner");
        var game = GetNode<GameController>("Game/GameController");
        var player = GetNode<HeroAnimator>("Game/Player");
        var damage = GetNode<Control>("Game/DamageLayer/Damage");
        var sfx = GetNode<SfxPlayer>("/root/SfxPlayer");
        var defeats = 0;
        var collisionless = false;
        EnemyController? contacted = null;
        EnemyController? removed = null;
        EnemyController? respawned = null;
        spawner.EnemyDefeated += _ => defeats++;
        spawner.EnemyContacted += enemy => contacted ??= enemy;
        spawner.EnemyRemoved += enemy => removed ??= enemy == contacted ? enemy : null;
        spawner.EnemySpawned += enemy =>
        {
            collisionless |= !enemy.IsActive || enemy.CollisionLayer == 0 || enemy.CollisionMask == 0;
            respawned ??= enemy == removed ? enemy : null;
        };

        // 1. Each enemy that arrives stops and winds up; it is still a live target and nobody is hurt yet. Both opening
        // Gremlins can arrive within a frame or two, so every swing is timed from its own start.
        var swingStarts = new System.Collections.Generic.Dictionary<EnemyController, double>();
        await WaitFor(() =>
        {
            foreach (var enemy in spawner.ActiveEnemies.Where(e => e.IsAttacking && !swingStarts.ContainsKey(e)))
            {
                swingStarts[enemy] = Now();
                Check(enemy.GlobalPosition.DistanceTo(player.GlobalPosition) <= ContactRadius + 0.05f, "Attacked from too far away.");
                Check(enemy.IsActive && contacted is null && game.LivesRemaining == 3, "The wind-up must not hurt yet.");
                Check(CurrentAnimation(enemy) == "Attack", $"The attacker plays '{CurrentAnimation(enemy)}', not Attack.");
            }

            return contacted;
        }, "No enemy reached the hero and struck.");

        // 2. The blow lands at the impact frame: one life, the damage flash and the hero's hit reaction, no slash.
        var attacker = contacted!;
        var landedAt = Now();
        Check(swingStarts.TryGetValue(attacker, out var startedAt), "The blow landed without a wind-up.");
        Check(Math.Abs(landedAt - startedAt - ImpactSeconds) < 0.06, $"The blow landed {landedAt - startedAt:0.00} s into the swing.");
        Check(game.LivesRemaining == 2 && !attacker.IsActive, "The blow must cost exactly one life and end the enemy.");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(damage.Visible && player.CurrentState == "Hit", "The blow must flash damage and play the hero's hit.");
        Check(sfx.CountPlaying(SfxId.SlashLight) == 0 && Engine.TimeScale == 1d && defeats == 0, "A blow is not a kill.");

        // 3. The attacker stays for its follow-through, then returns to the pool with collisions off.
        await WaitFor(() => removed, "The attacker never left.");
        Check(Now() - landedAt > 0.15, "The attacker vanished before its follow-through.");
        Check(attacker.CollisionLayer == 0 && attacker.CollisionMask == 0, "A pooled enemy must not collide.");

        // 4. The pooled enemy walks back in with collisions restored.
        await WaitFor(() => respawned, "The pooled enemy never came back.");
        Check(!collisionless, "Spawned enemies must collide.");

        // 5. An enemy cut down during its wind-up never lands its blow.
        var lives = game.LivesRemaining;
        var next = await WaitFor(() => spawner.ActiveEnemies.FirstOrDefault(e => e.IsAttacking && e.IsActive && !e.IsDecoy),
            "No second enemy wound up.");
        TypeCombo(next);
        Check(defeats == 1 && !next.IsAttacking, "Typing the combo during the wind-up must kill the attacker.");
        await Wait(0.4);
        Check(game.LivesRemaining == lives, "A killed attacker still landed its blow.");
    }

    private static string CurrentAnimation(EnemyController enemy) =>
        enemy.GetNode("Model").GetChildren().OfType<Node3D>().First(m => m.Visible)
            .GetNode<AnimationPlayer>("AnimationPlayer").CurrentAnimation;

    private static void TypeCombo(EnemyController enemy)
    {
        foreach (var phase in enemy.Combo.ExpectedInputs())
        {
            foreach (var element in phase.Elements)
            {
                var keys = element switch
                {
                    Tap tap => new[] { tap.Key },
                    Chord chord => chord.Keys.ToArray(),
                    _ => throw new InvalidOperationException($"The opening should not need {element.GetType().Name}.")
                };
                enemy.Feed(new InputFrame(keys, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));
            }
        }
    }

    private async Task<T> WaitFor<T>(Func<T?> probe, string failure) where T : class
    {
        var deadline = Now() + TimeoutSeconds;
        while (true)
        {
            if (probe() is { } value)
            {
                return value;
            }

            Check(Now() < deadline, failure);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    // Game time: the runner uses --fixed-fps, so wall-clock time does not match what the enemies see.
    private double _clock;

    public override void _Process(double delta) => _clock += delta;

    private double Now() => _clock;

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
