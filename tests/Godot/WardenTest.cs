using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

public partial class WardenTest : Node
{
    public override async void _Ready()
    {
        try
        {
            await CheckWarden();
            GD.Print("PASS: warden arrival, banner, stinger, stacked tag, summons, phases, finisher and slow motion.");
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
        // A population of one: once the Warden is on the street, anything that appears beside it is a summon.
        director.Config = new DifficultyConfig
        {
            WardenEverySeconds = 30, Stages = new Godot.Collections.Array<DifficultyStageData> { Stage(0), Stage(30) }
        };
        AddChild(game);
        await Until(() => spawner.ActiveEnemies.Count == 1);
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.F2, Pressed = false });
        await Frame();
        Check(director.CurrentStage == 1 && director.Elapsed >= 30d, "F2 did not skip to the next stage.");
        Check(game.GetNode<Label>("DebugOverlay/Hud/Banner").Text.Contains("WARDEN"), "No Warden banner.");

        // Clear the opening Gremlin; the Warden walks in as an extra enemy, so nothing replaces it.
        foreach (var enemy in spawner.ActiveEnemies.ToArray())
        {
            foreach (Tap tap in enemy.Combo.ExpectedInputs()[0].Elements)
            {
                Press(enemy, tap.Key);
            }
        }

        await Until(() => spawner.ActiveEnemies.Any(e => e.Definition.IsBoss));
        var warden = spawner.ActiveEnemies.First(e => e.Definition.IsBoss);
        var music = GetNode<MusicDirector>("/root/MusicDirector");
        Check(music.StingerPlayer.Playing && music.StingerPlayer.Stream.ResourcePath.Contains("warden"), "No Warden stinger.");
        var phases = warden.Combo.ExpectedInputs();
        Check(phases.Count is 3 or 4, $"The Warden needs a 3-4 phase combo, got {phases.Count}.");
        var rowHeights = warden.Tag.GetNode("Pips").GetChildren().OfType<Node3D>()
            .Where(n => n.Name.ToString().StartsWith("Phase", StringComparison.Ordinal))
            .Select(n => Mathf.Snapped(n.Position.Y, 0.01f)).Distinct().Count();
        Check(rowHeights == phases.Count, $"Each Warden phase needs its own tag row, got {rowHeights} rows.");
        Check(warden.EffectiveApproachTimeSeconds > 9f, "The Warden should walk at 0.4x speed.");

        var before = spawner.ActiveEnemies.Count;
        // Pooled enemies cache one model per type; the Warden's is the visible one.
        var walk = warden.GetNode("Model").GetChildren().OfType<Node3D>().First(model => model.Visible)
            .GetNode<AnimationPlayer>("AnimationPlayer");
        await Until(() => spawner.ActiveEnemies.Count >= before + 2);
        var minions = spawner.ActiveEnemies.Where(e => !e.Definition.IsBoss && e.GlobalPosition.DistanceTo(warden.GlobalPosition) < 3f).ToArray();
        Check(minions.Length >= 2 && minions.All(m => m.Combo.GlyphCount == 1), "The Warden should summon one-key Gremlins beside it.");
        Check(walk.CurrentAnimation == "Cast", $"Summoning should play Cast, played {walk.CurrentAnimation}.");
        spawner.SetSpawningEnabled(false);

        var finisher = game.GetNode<MeshInstance3D>("CombatFeedback/Finisher");
        for (var phase = 0; phase < phases.Count; phase++)
        {
            Check(warden.IsActive, $"The Warden died before phase {phase + 1}.");
            foreach (Tap tap in phases[phase].Elements)
            {
                Press(warden, tap.Key);
            }
        }

        Check(!warden.IsActive && finisher.Visible, "A Warden kill must start the finisher.");
        // No hit-stop any more: the finisher goes straight to its slow motion.
        Check(Math.Abs(Engine.TimeScale - 0.3) < 1e-6, $"The finisher slows time to 0.3, got {Engine.TimeScale}.");
        await Until(() => Engine.TimeScale == 1d);
        await Until(() => !finisher.Visible);
        game.QueueFree();
        await Frame();
    }

    private static DifficultyStageData Stage(float at) => new()
    {
        AtSeconds = at, BudgetMin = 3, BudgetMax = 4, Population = 1, RespawnDelay = 0.5f, ApproachTime = 6f,
        Unlocks = new Godot.Collections.Array<string> { "Tap" }, EnemyTypes = new Godot.Collections.Array<string> { "Gremlin" }
    };

    private static void Press(EnemyController enemy, GameKey key) =>
        enemy.Feed(new InputFrame(new[] { key }, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));

    private async Task Until(Func<bool> condition)
    {
        for (var frame = 0; frame < 6000 && !condition(); frame++)
        {
            await Frame();
        }

        Check(condition(), "Condition not met in time.");
    }

    private SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}
