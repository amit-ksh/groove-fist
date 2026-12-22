using System;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

public partial class CombatFeedbackTest : Node
{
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
        var player = game.GetNode<Node3D>("Player");
        var body = player.GetNode<Node3D>("Facing/Body");
        var rest = body.Transform;
        var run = GetNode<GameState>("/root/GameState").CurrentRun;
        // A strike into an empty lane before anything has spawned is a scored miss with fumble feedback.
        RhythmKit.StrikeNow(game, 0);
        var missed = run.InputAttempts == 1 && run.CorrectInputs == 0;
        // process_frame fires before nodes' _Process, so the stumble shows on the second.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        missed &= body.Transform != rest;
        var elapsed = 0d;
        var warnedAt = -1d;
        var edge = Vector3.Zero;
        var warnings = 0;
        spawner.SpawnWarningChanged += lane =>
        {
            if (lane.HasValue)
            {
                warnings++;
            }
        };
        while (spawner.ActiveEnemies.Count == 0 && elapsed < 6)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            elapsed += GetProcessDeltaTime();
            if (game.GetNodeOrNull<Node3D>("SpawnWarning") is { Visible: true } warning && warnedAt < 0d)
            {
                warnedAt = elapsed;
                edge = warning.GlobalPosition;
            }
        }

        Check(missed, "A miss with no enemy had no fumble feedback.");
        Check(warnedAt > 0d && Math.Abs(elapsed - warnedAt - EnemySpawner.WarningSeconds) < 0.04,
            $"Expected the edge to warn half a second before the spawn (warned {warnedAt:0.00}, spawned {elapsed:0.00}).");
        Check(warnings == 1, "One spawn produced multiple warnings.");
        var enemy = spawner.ActiveEnemies[0];
        edge.Y = 0;
        Check(edge.Normalized().Dot((enemy.GlobalPosition - player.GlobalPosition).Normalized()) > 0.99f, "Wrong edge warned.");
        Check(!game.GetNode<Node3D>("SpawnWarning").Visible, "Warning persisted after spawn.");
        Check(RhythmKit.Strike(game, enemy, -0.3) == Judgment.Miss, "A strike far before the beat must miss.");
        await Wait(0.05);
        Check(body.Transform != rest && player.Position == Vector3.Zero, "Fumble must move only the visual.");
        Check(run.Kills == 0 && Engine.TimeScale == 1d, "A miss triggered kill effects.");
        await Wait(0.3);
        Check(body.Transform == rest, "Fumble drifted.");
        var sfx = GetNode<SfxPlayer>("/root/SfxPlayer");
        var damage = game.GetNode<Control>("DamageLayer/Damage");
        Check(RhythmKit.Strike(game, enemy, 0.06) == Judgment.Great, "A strike 60 ms late must be Great.");
        Check(run.Kills == 1 && !enemy.Visible && !damage.Visible, "Defeat must not count as damage.");
        Check(sfx.CountPlaying(SfxId.SlashLight) + sfx.CountPlaying(SfxId.ChordSpin) == 1, "No slash voice.");
        Check(game.GetNode<Node3D>("CombatFeedback/Strike0").Visible, "Missing impact after pooling.");        Check(Engine.TimeScale == 0.05 && camera.HOffset != 0, "No hit-stop or shake.");
        GetTree().Paused = true;
        Check(Engine.TimeScale == 1d && camera.HOffset == 0 && camera.VOffset == 0, "Pause leaked hit-stop or shake.");
        GetTree().Paused = false;
        spawner.SetSpawningEnabled(false);
        await Wait(0.6);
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
        run.RecordMiss();
        Check(!damage.Visible, "Repeated state notification flashed again.");
        run.LoseLife();
        run.LoseLife();
        Check(GetTree().Paused && damage.Visible, "Last-life feedback missing at Game Over.");
        await Wait(0.7);
        Check(GetTree().Paused && !damage.Visible, "Game Over froze the vignette.");
    }

    private SignalAwaiter Wait(double seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}