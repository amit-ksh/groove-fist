using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Tests;

/// <summary>The rhythm rules end to end in the real game scene (GDD 3–7).</summary>
public partial class RhythmTest : Node
{
    public override async void _Ready()
    {
        try
        {
            await CheckJudgements();
            await CheckDiagonalThroughInput();
            await CheckContact();
            await CheckBruiser();
            await CheckTwins();
            await CheckPhantom();
            await CheckRunner();
            GD.Print("PASS: judgement windows, diagonal input, contact, bruiser, twins, phantom and runner.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CheckJudgements()
    {
        var (game, spawner, run) = await Start("Gremlin", diagonals: 0f);
        var enemy = await Next(spawner);
        var conductor = game.GetNode<RhythmConductor>("Conductor");
        Check(Math.Abs(enemy.ArrivalBeat - Math.Round(enemy.ArrivalBeat)) < 1e-9, "Wave 1 arrives on whole beats.");
        Check(Math.Abs(enemy.ArrivalTime - conductor.Clock.TimeOf(enemy.ArrivalBeat)) < 1e-9, "Arrival is pinned to the beat grid.");
        Check(RhythmKit.Strike(game, enemy, -0.2) == Judgment.Miss && enemy.IsActive && run.Streak == 0,
            "Striking 200 ms early must miss and leave the enemy walking.");
        Check(RhythmKit.Strike(game, enemy, 0.1) == Judgment.Good, "100 ms late must be Good.");
        Check(!enemy.IsActive && run.Kills == 1 && run.Streak == 1 && run.Goods == 1, "A Good hit must kill a Punk.");
        Check(game.GetNode<RoninRumble.Ui.HudController>("DebugOverlay/Hud").JudgmentText == "GOOD", "The HUD must show the judgement.");
        var second = await Next(spawner);
        var before = run.Score;
        Check(RhythmKit.Strike(game, second, -0.03) == Judgment.Perfect, "30 ms early must be Perfect.");
        Check(run.Score - before == ScoreCalculator.HitScore(Judgment.Perfect, 1), "A second hit scores with the streak.");
        await Stop(game);
    }

    /// <summary>Up and right pressed together through the real input path strike the north-east lane on the beat.</summary>
    private async Task CheckDiagonalThroughInput()
    {
        var (game, spawner, run) = await Start("Gremlin", diagonals: 1f);
        var enemy = await Until(() => spawner.ActiveEnemies.FirstOrDefault(e => Lanes.IsDiagonal(e.Lane)));
        spawner.SetSpawningEnabled(false);
        var conductor = game.GetNode<RhythmConductor>("Conductor");
        var keys = Lanes.Keys(enemy.Lane).Select(Action).ToArray();
        int? missedLane = -1;
        var pressedAt = 0d;
        game.GetNode<GameController>("GameController").Missed += lane => { missedLane = lane; pressedAt = conductor.Now; };
        // Press so the key-down lands on the arrival: the chord window delays the frame, not the timing.
        await Until(() => conductor.Now >= enemy.ArrivalTime - 0.01 ? enemy : null);
        // The chord window runs on real time; under --fixed-fps game time races it, so hold game time nearly still
        // while the window closes. Judging still uses the key-down time.
        Engine.TimeScale = 0.01;
        Input.ParseInputEvent(new InputEventAction { Action = keys[0], Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = keys[1], Pressed = true });
        await Until(() => run.InputAttempts > 0 ? enemy : null);
        Engine.TimeScale = 1d;
        Input.ParseInputEvent(new InputEventAction { Action = keys[0], Pressed = false });
        Input.ParseInputEvent(new InputEventAction { Action = keys[1], Pressed = false });
        Check(run.Kills == 1 && run.CorrectInputs == 1 && !enemy.IsActive,
            $"A two-key press on the beat must strike the diagonal (attempts {run.InputAttempts}, kills {run.Kills}, " +
            $"enemy lane {enemy.Lane}, struck lane {missedLane}, arrival {enemy.ArrivalTime:0.000}, judged at {pressedAt:0.000}).");
        await Stop(game);
    }

    private async Task CheckContact()
    {
        var (game, spawner, run) = await Start("Gremlin", diagonals: 0f);
        var enemy = await Next(spawner);
        spawner.SetSpawningEnabled(false);
        await Until(() => enemy.IsActive ? null : enemy);
        Check(run.Lives == RunState.StartingLives - 1, "An unstruck enemy passing the ring must cost a life.");
        await Stop(game);
    }

    private async Task CheckBruiser()
    {
        var (game, spawner, run) = await Start("Brute", diagonals: 0f);
        var bruiser = await Next(spawner);
        var armor = bruiser.FindChildren("*Armor", nameof(MeshInstance3D), true, false).Cast<Node3D>().Single();
        Check(armor.Visible && bruiser.HitsLeft == 2, "A Bruiser starts armoured with two hits.");
        var lane = bruiser.Lane;
        var beat = bruiser.ArrivalBeat;
        Check(RhythmKit.Strike(game, bruiser) == Judgment.Perfect, "First strike not Perfect.");
        Check(bruiser.IsActive && !armor.Visible && run.Kills == 0, "The first hit breaks the armour only.");
        Check(bruiser.Lane == lane && Math.Abs(bruiser.ArrivalBeat - beat - EnemySpawner.ReturnBeats) < 1e-9,
            "The Bruiser returns in the same lane two beats later.");
        RhythmKit.Strike(game, bruiser);
        Check(!bruiser.IsActive && run.Kills == 1 && run.Streak == 2, "The second hit finishes him.");
        await Stop(game);
    }

    private async Task CheckTwins()
    {
        var (game, spawner, run) = await Start("Splitter", diagonals: 0f);
        var twins = await Next(spawner);
        var (twinsLane, twinsBeat) = (twins.Lane, twins.ArrivalBeat);
        RhythmKit.Strike(game, twins);
        spawner.SetSpawningEnabled(false);
        var punks = spawner.ActiveEnemies.Where(e => e.Definition.EnemyName == "Gremlin").ToArray();
        Check(run.Kills == 1 && punks.Length == 2, $"Twins must split into two Punks, got {punks.Length}.");
        Check(punks.Select(p => Lanes.Wrap(p.Lane - twinsLane)).OrderBy(d => d).SequenceEqual(new[] { 1, 7 }),
            "The Punks come from the lanes either side.");
        Check(punks.All(p => Math.Abs(p.ArrivalBeat - twinsBeat - EnemySpawner.ReturnBeats) < 1e-9),
            "They arrive two beats after the split.");
        await Stop(game);
    }

    private async Task CheckPhantom()
    {
        var (game, spawner, run) = await Start("Ghost", diagonals: 0f);
        var passer = await Next(spawner);
        Check(passer.IsDecoy, "Phantoms are decoys.");
        spawner.SetSpawningEnabled(false);
        await Until(() => passer.IsActive ? null : passer);
        Check(run.Lives == RunState.StartingLives && run.Score == RunState.DecoyPassBonus, "A passing Phantom pays and costs nothing.");
        await Stop(game);

        (game, spawner, run) = await Start("Ghost", diagonals: 0f);
        var struck = await Next(spawner);
        Check(RhythmKit.Strike(game, struck) == Judgment.Miss && run.Streak == 0 && run.Kills == 0 && run.InputAttempts == 1,
            "Striking a Phantom is a miss.");
        await Stop(game);
    }

    private async Task CheckRunner()
    {
        var (game, spawner, _) = await Start("Dasher", diagonals: 0f);
        var conductor = game.GetNode<RhythmConductor>("Conductor");
        var runner = await Next(spawner);
        var walk = runner.ArrivalBeat - conductor.Beat;
        Check(walk < 6d / 1.6d + 0.2d, $"A Runner covers the street in fewer beats, took {walk:0.00}.");
        await Stop(game);
    }

    private async Task<(Node Game, EnemySpawner Spawner, RunState Run)> Start(string types, float diagonals)
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 5;
        game.GetNode<DifficultyDirector>("DifficultyDirector").Config =
            RhythmKit.Config(types, notesPerBar: 1f, approachBeats: 6f, diagonalChance: diagonals, maxOnScreen: 3);
        AddChild(game);
        await Frame();
        return (game, spawner, GetNode<GameState>("/root/GameState").CurrentRun);
    }

    private async Task Stop(Node game)
    {
        GetTree().Paused = false;
        game.QueueFree();
        await Frame();
    }

    private async Task<EnemyController> Next(EnemySpawner spawner) =>
        await Until(() => spawner.ActiveEnemies.FirstOrDefault(e => e.IsActive));

    private async Task<T> Until<T>(Func<T?> probe) where T : class
    {
        for (var frame = 0; frame < 4000; frame++)
        {
            if (probe() is { } found)
            {
                return found;
            }

            await Frame();
        }

        throw new InvalidOperationException("Condition not met in time.");
    }

    private static string Action(RoninRumble.Inputs.GameKey key) => key switch
    {
        RoninRumble.Inputs.GameKey.Up => "dir_up",
        RoninRumble.Inputs.GameKey.Down => "dir_down",
        RoninRumble.Inputs.GameKey.Left => "dir_left",
        _ => "dir_right"
    };

    private SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private static void Check(bool success, string reason) => RhythmKit.Check(success, reason);
}
