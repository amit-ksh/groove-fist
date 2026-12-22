using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

public partial class AdvancedCombosTest : Node
{
    public override async void _Ready()
    {
        try
        {
            await CheckModifierTags();
            await CheckDecoy();
            await CheckBrute();
            await CheckSplitter();
            await CheckDasher();
            await CheckLockOn();
            GD.Print("PASS: reverse/mirror tags and input, decoy pass and strike, brute armour, splitter, dasher pause, lock-on.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task CheckModifierTags()
    {
        var target = new Node3D();
        AddChild(target);
        var enemy = GD.Load<PackedScene>("res://scenes/actors/Enemy.tscn").Instantiate<EnemyController>();
        AddChild(enemy);
        var gremlin = GD.Load<EnemyDefinition>("res://data/enemies/gremlin.tres");
        var written = new ComboElement[] { new Tap(GameKey.Left), new Tap(GameKey.A), new Tap(GameKey.Up) };

        enemy.Activate(1, gremlin, Combo(ComboModifier.Reverse, written), new Vector3(10, 0, 0), target, 6f);
        Check(PipText(enemy) == "←○↑", $"Reverse must show the written order, showed {PipText(enemy)}.");
        Check(Icons(enemy) == "↺" && enemy.Tag.FindChild("ModifierFrame", true, false) is not null, "Reverse needs ↺ and a frame.");
        CheckAttire(enemy, GameKey.Up);
        Check(Press(enemy, GameKey.Left) == MatchResult.Failed, "Reverse accepted the written first key.");
        Check(Press(enemy, GameKey.Up) == MatchResult.Progress, "Reverse rejected the last written key.");
        CheckAttire(enemy, GameKey.A);
        Press(enemy, GameKey.A);
        Check(Press(enemy, GameKey.Left) == MatchResult.Completed, "Reverse did not complete.");

        enemy.Activate(2, gremlin, Combo(ComboModifier.Mirror, written), new Vector3(10, 0, 0), target, 6f);
        Check(PipText(enemy) == "←○↑" && Icons(enemy) == "⇄", "Mirror must show the written keys and ⇄.");
        CheckAttire(enemy, GameKey.Left);
        Check(Press(enemy, GameKey.Left) == MatchResult.Failed, "Mirror accepted the written key.");
        Press(enemy, GameKey.Right);
        Press(enemy, GameKey.D);
        Check(Press(enemy, GameKey.Up) == MatchResult.Completed, "Mirror did not complete with mirrored keys.");

        enemy.Activate(3, gremlin, Combo(ComboModifier.None, written), new Vector3(10, 0, 0), target, 6f);
        Check(Icons(enemy) == string.Empty && enemy.Tag.FindChild("ModifierFrame", true, false) is null,
            "A plain combo kept the modifier marks after pooling.");
        enemy.QueueFree();
        target.QueueFree();
        await Frame();
    }

    private async Task CheckDecoy()
    {
        var (game, spawner, run) = await StartGame("Ghost");
        var ghost = await NextEnemy(spawner);
        Check(ghost.IsDecoy && Icons(ghost) == "✕", "Decoys must show ✕.");
        var lives = run.Lives;
        await Until(() => !ghost.IsActive, 20);
        Check(run.Lives == lives && run.Score == RunState.DecoyPassBonus, $"Decoy pass: lives {run.Lives}, score {run.Score}.");

        var struck = await NextEnemy(spawner);
        run.RecordKill(100);
        Check(run.CleanKills == 1, "Setup kill missing.");
        foreach (Tap tap in struck.Combo.ExpectedInputs()[0].Elements)
        {
            Press(struck, tap.Key);
        }

        Check(!struck.IsActive && run.CleanKills == 0 && run.Score == RunState.DecoyPassBonus + 100 && run.Kills == 1,
            "Striking a decoy must reset the streak and score nothing.");
        game.QueueFree();
        await Frame();
    }

    private async Task CheckBrute()
    {
        var (game, spawner, run) = await StartGame("Brute");
        var brute = await NextEnemy(spawner);
        Check(brute.Combo.Phases.Count == 2, "Brutes need a two-phase combo.");
        var armor = (Node3D)brute.FindChildren("*Armor", nameof(MeshInstance3D), true, false)[0];
        Check(armor.Visible, "Armour must start intact.");
        var broken = 0;
        brute.PhaseBroken += _ => broken++;
        var phases = brute.Combo.ExpectedInputs();
        Clear(brute, phases[0]);
        Check(broken == 1 && !armor.Visible && brute.IsActive, "Clearing phase one must break the armour only.");
        Clear(brute, phases[1]);
        Check(!brute.IsActive && run.Kills == 1, "Clearing phase two must kill the Brute.");
        game.QueueFree();
        await Frame();
    }

    private async Task CheckSplitter()
    {
        var (game, spawner, run) = await StartGame("Splitter");
        var splitter = await NextEnemy(spawner);
        var origin = splitter.GlobalPosition;
        Clear(splitter, splitter.Combo.ExpectedInputs()[0]);
        var splitlings = spawner.ActiveEnemies.Where(e => e.Definition.EnemyName == "Gremlin").ToArray();
        Check(run.Kills == 1 && splitlings.Length == 2, $"Splitter must burst into two Gremlins, got {splitlings.Length}.");
        foreach (var gremlin in splitlings)
        {
            Check(gremlin.Combo.GlyphCount == 1, "Splitlings carry one-key tags.");
            Check(gremlin.GlobalPosition.DistanceTo(origin) < 3f, "Splitlings must appear where the Splitter died.");
        }

        Check(splitlings[0].FirstKey != splitlings[1].FirstKey, "Splitlings must not share a first key.");
        // Step 21: with several enemies up, only the target's tag shows.
        await Frame();
        await Frame();
        var shown = spawner.ActiveEnemies.Where(e => e.Tag.Visible).ToArray();
        Check(shown.Length == 1 && shown[0].Tag.IsTargeted, $"Exactly the target's tag must show, {shown.Length} did.");
        game.QueueFree();
        await Frame();
    }

    private async Task CheckDasher()
    {
        var (game, spawner, _) = await StartGame("Dasher");
        var dasher = await NextEnemy(spawner);
        var player = game.GetNode<Node3D>("Player");
        var stillFrames = 0;
        var fastest = 0f;
        var last = dasher.GlobalPosition.DistanceTo(player.GlobalPosition);
        while (dasher.IsActive)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            var distance = dasher.GlobalPosition.DistanceTo(player.GlobalPosition);
            stillFrames += Mathf.IsEqualApprox(distance, last) ? 1 : 0;
            fastest = Math.Max(fastest, last - distance);
            last = distance;
        }

        Check(stillFrames >= 25, $"The Dasher should pause for about half a second, paused {stillFrames} frames.");
        var cruise = dasher.EffectiveApproachTimeSeconds;
        Check(fastest * 60f > 6f, $"The Dasher should burst after its pause (top speed {fastest * 60f:0.0} m/s, plan {cruise:0.00} s).");
        game.QueueFree();
        await Frame();
    }

    private async Task CheckLockOn()
    {
        var (game, spawner, _) = await StartGame("Gremlin", 3);
        var controller = game.GetNode<GameController>("GameController");
        await Until(() => spawner.ActiveEnemies.Count == 3, 20);
        var first = Targeted(spawner);
        Check(first is not null, "Auto-targeting picked nothing.");
        var seen = new System.Collections.Generic.HashSet<int> { first!.Id };
        for (var i = 0; i < 3; i++)
        {
            Input.ParseInputEvent(new InputEventAction { Action = "lock_on", Pressed = true });
            Input.ParseInputEvent(new InputEventAction { Action = "lock_on", Pressed = false });
            await Frame();
            await Frame();
            seen.Add(Targeted(spawner)!.Id);
        }

        Check(seen.Count == 3, $"Tab should cycle through all three enemies, saw {seen.Count}.");
        var locked = Targeted(spawner)!;
        await Wait(1.5);
        Check(Targeted(spawner) == locked && controller.ActiveEnemyCount == 3, "Lock-on must hold while enemies move.");
        game.QueueFree();
        await Frame();
    }

    private async Task<(Node Game, EnemySpawner Spawner, RunState Run)> StartGame(string type, int maxOnScreen = 1)
    {
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
        spawner.Seed = 5;
        game.GetNode<DifficultyDirector>("DifficultyDirector").Config = new DifficultyConfig
        {
            Stages = new Godot.Collections.Array<DifficultyStageData>
            {
                new()
                {
                    AtSeconds = 0, BudgetMin = 3, BudgetMax = 4, Population = maxOnScreen, RespawnDelay = 0.6f,
                    ApproachTime = 4f, Unlocks = new Godot.Collections.Array<string> { "Tap" },
                    EnemyTypes = new Godot.Collections.Array<string> { type }
                }
            }
        };
        AddChild(game);
        await Frame();
        return (game, spawner, GetNode<GameState>("/root/GameState").CurrentRun);
    }

    private static EnemyController? Targeted(EnemySpawner spawner) =>
        spawner.ActiveEnemies.FirstOrDefault(e => e.Tag.GetNode<Node3D>("Pips").Scale.X > 1.01f);

    private static Combo Combo(ComboModifier modifier, ComboElement[] elements) =>
        new(new[] { new ComboPhase(elements) }, modifier, false);

    private static string PipText(EnemyController enemy) => string.Concat(enemy.Tag.GetNode("Pips").GetChildren()
        .OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("Phase", StringComparison.Ordinal))
        .Select(n => n.GetChild<Label3D>(0).Text));

    private static string Icons(EnemyController enemy) => string.Concat(enemy.Tag.GetNode("Pips").GetChildren()
        .OfType<Label3D>().Where(n => n.Name.ToString().StartsWith("ModifierIcon", StringComparison.Ordinal))
        .Select(n => n.Text));

    private static void CheckAttire(EnemyController enemy, GameKey key)
    {
        var appearance = KeyPalette.Get(key);
        var mesh = (MeshInstance3D)enemy.GetNode("Model").FindChildren("*", nameof(MeshInstance3D), true, false)[0];
        for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
        {
            if (mesh.Mesh.SurfaceGetMaterial(surface).ResourceName == "AttireLeft")
            {
                var tint = (Color)((ShaderMaterial)mesh.GetSurfaceOverrideMaterial(surface)).GetShaderParameter("tint");
                Check(tint.IsEqualApprox(new Color(appearance.Red, appearance.Green, appearance.Blue)),
                    $"Attire should show the written key {key}.");
                return;
            }
        }

        throw new InvalidOperationException("No attire surface.");
    }

    private static void Clear(EnemyController enemy, ComboPhase phase)
    {
        foreach (var element in phase.Elements)
        {
            switch (element)
            {
                case Tap tap:
                    Press(enemy, tap.Key);
                    break;
                case Mash mash:
                    for (var i = 0; i < mash.Count; i++)
                    {
                        Press(enemy, mash.Key);
                    }

                    break;
                default:
                    throw new InvalidOperationException($"Test stages only unlock taps, got {element}.");
            }
        }
    }

    private static MatchResult Press(EnemyController enemy, GameKey key) =>
        enemy.Feed(new InputFrame(new[] { key }, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));

    private async Task<EnemyController> NextEnemy(EnemySpawner spawner)
    {
        await Until(() => spawner.ActiveEnemies.Count > 0, 20);
        return spawner.ActiveEnemies[0];
    }

    private async Task Until(Func<bool> condition, double timeoutSeconds)
    {
        var end = GetTree().CreateTimer(timeoutSeconds);
        while (!condition())
        {
            if (end.TimeLeft <= 0)
            {
                throw new TimeoutException("Condition not met in time.");
            }

            await Frame();
        }
    }

    private SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private SignalAwaiter Wait(double seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}
