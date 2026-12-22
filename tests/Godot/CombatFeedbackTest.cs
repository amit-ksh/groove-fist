using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

public partial class CombatFeedbackTest : Node
{
    // Long enough for every kill's strike and shake to finish before the damage checks.
    private const double StrikeExpirySeconds = 0.6;

    public override async void _Ready()
    {
        try
        {
            await CheckFeedback();
            GD.Print("PASS: spawn warning, fumble, glyphs, kill, pause cleanup and life loss.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CheckFeedback()
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 3;
        AddChild(game);
        var camera = GetViewport().GetCamera3D();
        var player = game.GetNode<HeroAnimator>("Player");
        var bodyMesh = (MeshInstance3D)player.GetNode("Facing/Body").FindChildren("*", nameof(MeshInstance3D), true, false)[0];
        // A wrong key: the hero whiffs and blinks red.
        bool Fumbling() => player.CurrentState == "Whiff" && bodyMesh.MaterialOverlay is not null;
        var run = GetNode<GameState>("/root/GameState").CurrentRun;
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.J, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.J, Pressed = false });
        var elapsed = 0d;
        var warnedAt = 0d;
        var edge = Vector3.Zero;
        var missed = false;
        var warnings = 0;
        var cleared = false;
        // Only warnings before the first spawn count: the next queued enemy may raise its own on that same frame.
        var spawned = false;
        spawner.EnemySpawned += _ => spawned = true;
        spawner.SpawnWarningChanged += lane =>
        {
            cleared |= !lane.HasValue && !spawned;
            if (lane.HasValue && !spawned)
            {
                warnings++;
            }
        };
        while (spawner.ActiveEnemies.Count == 0 && elapsed < 2.6)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            elapsed += GetProcessDeltaTime();
            missed |= run.InputAttempts == 1 && Fumbling();
            if (game.GetNodeOrNull<Node3D>("SpawnWarning") is { Visible: true } warning && warnedAt == 0d)
            {
                warnedAt = elapsed;
                edge = warning.GlobalPosition;
            }
        }

        Check(missed && run.CorrectInputs == 0, "Scored miss with no target had no fumble feedback.");
        // The opening fills the street 1 s in (the first stage's respawn delay); the warning leads it by 0.5 s.
        Check(Math.Abs(warnedAt - 0.5d) < 0.05, $"Expected edge warning at 0.5 s, got {warnedAt}.");
        Check(Math.Abs(elapsed - warnedAt - 0.5) < 0.03, "Expected a half-second lead.");
        Check(warnings == 1, "One spawn produced multiple warnings.");
        var enemy = spawner.ActiveEnemies[0];
        edge.Y = 0;
        Check(edge.Normalized().Dot(enemy.GlobalPosition.Normalized()) > 0.99f, "Wrong edge reserved.");
        // The spawn clears its warning (the next queued enemy may raise its own on the same frame).
        Check(cleared, "The spawn did not clear its warning.");
        var wrong = enemy.FirstKey == GameKey.Up ? GameKey.Down : GameKey.Up;
        Press(enemy, wrong);
        await Wait(0.05);
        Check(Fumbling() && player.Position == Vector3.Zero, "Fumble must play the whiff and blink red, in place.");
        Check(enemy.Tag.Visible, "The reset tag must stay up while it blinks red.");
        Check(run.Kills == 0 && Engine.TimeScale == 1d, "Wrong key triggered kill effects.");
        await Wait(0.4);
        Check(bodyMesh.MaterialOverlay is null && player.CurrentState == "Idle", "Fumble did not settle.");
        var sfx = GetNode<SfxPlayer>("/root/SfxPlayer");
        var damage = game.GetNode<Control>("DamageLayer/Damage");
        var pops = 0;
        enemy.Tag.GlyphCleared += _ => pops++;
        foreach (Tap tap in enemy.Combo.ExpectedInputs()[0].Elements)
        {
            Press(enemy, tap.Key);
        }

        Check(run.Kills == 1 && !enemy.Visible && !damage.Visible, "Defeat must not count as damage.");
        Check(pops == enemy.Combo.GlyphCount, $"Expected one pop per resolved tap, including the killing blow: {pops} pops for {enemy.Combo.GlyphCount} glyphs.");
        Check(sfx.CountPlaying(SfxId.SlashLight) == 1, "No slash voice.");
        Check(game.GetNode<Node3D>("CombatFeedback/Strike0").Visible, "Missing impact after pooling.");
        Check(game.GetNode<Label3D>("CombatFeedback/Pop0").Visible, "Missing glyph after pooling.");
        // A kill shakes the camera but never stops time: fast players chain kills without a freeze.
        Check(Engine.TimeScale == 1d && camera.HOffset != 0, "A kill must shake without hit-stop.");
        GetTree().Paused = true;
        Check(Engine.TimeScale == 1d && camera.HOffset == 0 && camera.VOffset == 0, "Pause leaked the shake.");
        GetTree().Paused = false;
        spawner.SetSpawningEnabled(false);
        // Clear the rest of the opening now, so no enemy reaches the hero and costs a life during the damage checks.
        foreach (var other in spawner.ActiveEnemies.ToArray())
        {
            foreach (Tap tap in other.Combo.ExpectedInputs()[0].Elements)
            {
                Press(other, tap.Key);
            }
        }

        Check(spawner.ActiveEnemies.Count == 0 && run.Lives == RunState.StartingLives, "Opening enemies left on the street.");
        await Wait(StrikeExpirySeconds);
        var timeout = Time.GetTicksMsec() + 1500;
        while (sfx.CountPlaying(SfxId.SlashLight) > 0 && Time.GetTicksMsec() < timeout)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(sfx.CountPlaying(SfxId.SlashLight) == 0, "Slash did not finish on the real-time audio clock.");
        Check(!game.GetNode<Node3D>("CombatFeedback/Strike0").Visible, "Strike did not expire.");
        run.LoseLife();
        Check(damage.Visible, "No vignette on life loss.");
        Check(damage.GetChildCount() == 2, "The lost heart did not break into two pieces.");
        var left = damage.GetChild<Node2D>(0);
        var right = damage.GetChild<Node2D>(1);
        var center = left.GlobalPosition;
        // The lost (third) heart sat just right of the two hearts still shown, on the same line.
        var lives = game.GetNode<Label>("DebugOverlay/Hud/LivesLabel");
        var remaining = lives.GetCharacterBounds(lives.Text.Length - 1);
        remaining.Position += lives.GlobalPosition;
        Check(center.X > remaining.End.X && center.X < remaining.End.X + 4 * remaining.Size.X &&
              center.Y > remaining.Position.Y && center.Y < remaining.End.Y, "Heart fragments missed the third heart.");
        await Wait(0.1);
        Check(left.GlobalPosition.X < center.X && right.GlobalPosition.X > center.X, "Heart halves did not separate.");
        GetTree().Paused = true;
        await Wait(0.6);
        Check(damage.Visible, "User pause did not freeze the damage pulse.");
        GetTree().Paused = false;
        await Wait(0.7);
        run.RecordInput(false);
        Check(!damage.Visible, "Repeated state notification flashed again.");
        run.LoseLife();
        run.LoseLife();
        Check(GetTree().Paused && damage.Visible, "Last-life feedback missing at Game Over.");
        await Wait(0.7);
        Check(GetTree().Paused && !damage.Visible, "Game Over froze the vignette.");
    }

    private static void Press(EnemyController enemy, GameKey key) =>
        enemy.Feed(new InputFrame(new[] { key }, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));

    private SignalAwaiter Wait(double seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}