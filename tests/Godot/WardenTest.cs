using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Tests;

public partial class WardenTest : Node
{
    public override async void _Ready()
    {
        try
        {
            await CheckWarden();
            GD.Print("PASS: warden arrival, banner, stinger, summons, lane-stepping hits, finisher and slow motion.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CheckWarden()
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 21;
        var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
        var config = RhythmKit.Config("Gremlin", notesPerBar: 1f, approachBeats: 6f);
        config.WardenEveryWaves = 2;
        var second = (DifficultyWaveData)config.Waves[0].Duplicate();
        second.Wave = 2;
        second.NotesPerBar = 0f;
        config.Waves.Add(second);
        director.Config = config;
        AddChild(game);
        await Frame();
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = false });
        await Frame();
        Check(director.CurrentWave == 2, "F2 did not advance the wave.");
        Check(game.GetNode<Label>("DebugOverlay/Hud/WaveBanner").Text.Contains("WARDEN"), "No Warden banner.");

        await Until(() => spawner.ActiveEnemies.Any(e => e.Definition.IsBoss));
        var warden = spawner.ActiveEnemies.First(e => e.Definition.IsBoss);
        var music = GetNode<MusicDirector>("/root/MusicDirector");
        Check(music.StingerPlayer.Playing && music.StingerPlayer.Stream.ResourcePath.Contains("warden"), "No Warden stinger.");
        Check(warden.HitsLeft is 3 or 4, $"The Warden needs 3-4 hits, got {warden.HitsLeft}.");
        Check(!Lanes.IsDiagonal(warden.Lane), "A boss arrives from a straight lane.");
        var conductor = game.GetNode<RhythmConductor>("Conductor");
        Check(warden.ArrivalBeat - conductor.Beat > 8d, "The Warden should take the long, slow walk in.");

        var walk = warden.GetNode("Model").GetChild(0).GetNode<AnimationPlayer>("AnimationPlayer");
        var before = spawner.ActiveEnemies.Select(e => e.Id).ToHashSet();
        var cast = string.Empty;
        warden.SummonRequested += _ => cast = walk.CurrentAnimation;
        await Until(() => cast.Length > 0);
        Check(cast == "Cast", $"Summoning should play Cast, played {cast}.");
        var summoned = spawner.ActiveEnemies.Where(e => !before.Contains(e.Id)).ToArray();
        Check(summoned.Length >= 1 && summoned.All(e => !e.Definition.IsBoss && e.Lane != warden.Lane && e.HitsLeft == 1),
            $"Summons are single-hit Punks in other lanes ({summoned.Length} new).");
        spawner.SetSpawningEnabled(false);

        var finisher = game.GetNode<MeshInstance3D>("CombatFeedback/Finisher");
        var hits = warden.HitsLeft;
        for (var hit = 1; hit < hits; hit++)
        {
            var lane = warden.Lane;
            var beat = warden.ArrivalBeat;
            Check(RhythmKit.Strike(game, warden) == Judgment.Perfect, "An on-beat strike on the Warden was not Perfect.");
            Check(warden.IsActive, $"The Warden fell after {hit} of {hits} hits.");
            Check(Math.Abs(Lanes.Wrap(warden.Lane - lane)) is 2 or 6, "After a hit the Warden steps two lanes round the ring.");
            Check(Math.Abs(warden.ArrivalBeat - beat - EnemySpawner.ReturnBeats) < 1e-9, "The Warden returns two beats later.");
        }

        RhythmKit.Strike(game, warden);
        Check(!warden.IsActive && finisher.Visible, "A Warden kill must start the finisher.");
        Check(Engine.TimeScale < 0.1, "The finisher should open with hit-stop.");
        await Until(() => Engine.TimeScale > 0.1);
        Check(Math.Abs(Engine.TimeScale - 0.3) < 1e-6, $"After hit-stop the finisher slows time to 0.3, got {Engine.TimeScale}.");
        await Until(() => Engine.TimeScale == 1d);
        await Until(() => !finisher.Visible);
        game.QueueFree();
        await Frame();
    }

    private async Task Until(Func<bool> condition)
    {
        for (var frame = 0; frame < 9000 && !condition(); frame++)
        {
            await Frame();
        }

        Check(condition(), "Condition not met in time.");
    }

    private SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private static void Check(bool success, string reason) => RhythmKit.Check(success, reason);
}
