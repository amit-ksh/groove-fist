using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Fx;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Tests;

public partial class OverdriveTest : Node
{
    private Node _game = null!;
    private EnemySpawner _spawner = null!;
    private OverdriveController _overdrive = null!;
    private ColorGradeController _grade = null!;
    private ScoreManager _score = null!;
    private MusicDirector _music = null!;
    private RunState _run = null!;

    public override async void _Ready()
    {
        try
        {
            await Start();
            await CheckCharging();
            await CheckActive();
            await CheckWrongKeyEnds();
            await CheckTimeout();
            await CheckLastLifeAndExit();
            GD.Print("PASS: overdrive meter, trigger, slow-mo, x2, mastered tags, hit-stop base, cancel, timeout, crimson grade.");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task Start()
    {
        _game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        _spawner = _game.GetNode<EnemySpawner>("EnemySpawner");
        _spawner.Seed = 9;
        _game.GetNode<DifficultyDirector>("DifficultyDirector").Config = new DifficultyConfig
        {
            Waves = new Godot.Collections.Array<DifficultyWaveData>
            {
                new()
                {
                    Wave = 1, BudgetMin = 2, BudgetMax = 3, MaxOnScreen = 2, SpawnInterval = 0.4f, ApproachTime = 30f,
                    Unlocks = new Godot.Collections.Array<string> { "Tap", "Chord", "Reverse" }, ModifierChance = 1f
                }
            }
        };
        AddChild(_game);
        _overdrive = _game.GetNode<OverdriveController>("Overdrive");
        _grade = _game.GetNode<ColorGradeController>("ColorGrade");
        _score = _game.GetNode<ScoreManager>("ScoreManager");
        _music = GetNode<MusicDirector>("/root/MusicDirector");
        _run = GetNode<GameState>("/root/GameState").CurrentRun;
        await Frame();
    }

    private async Task CheckCharging()
    {
        await Kill();
        await Kill();
        Check(Math.Abs(_overdrive.Meter.Charge - 2 * OverdriveMeter.KillCharge) < 1e-6, $"Two kills charged {_overdrive.Meter.Charge}.");
        Check(Bar() == 16 && Label().Text == "OVERDRIVE", $"HUD shows {Bar()} '{Label().Text}'.");
        PressOverdrive();
        await Frame();
        Check(!_overdrive.IsActive, "Overdrive started before the meter was full.");
        Fill();
        Check(Bar() == 100 && Label().Text.StartsWith("SPACE", StringComparison.Ordinal), "A full meter must prompt SPACE.");
    }

    private async Task CheckActive()
    {
        PressOverdrive();
        await Frame();
        Check(_overdrive.IsActive && _score.IsOverdriveActive, "Space did not start Overdrive.");
        // A kill's real-time hit-stop may still be running; Overdrive sets the scale it returns to.
        await Until(() => Engine.TimeScale > 0.1);
        Check(Math.Abs(Engine.TimeScale - OverdriveMeter.TimeScale) < 1e-6, $"Time scale {Engine.TimeScale}, expected 0.6.");
        Check(_music.IsLowPassEnabled, "Music is not filtered during Overdrive.");
        Check(HeroRim() > 0.4f, "The hero does not glow.");
        await Wait(0.3);
        Check(_grade.Weight > 0.99f, $"Crimson grade at {_grade.Weight} after 0.4 real seconds.");

        await Until(() => _spawner.ActiveEnemies.Any(e => e.Combo.Modifier == ComboModifier.None && !e.Combo.HasChord));
        var spawned = _spawner.ActiveEnemies.Last();
        Check(spawned.Combo.Modifier == ComboModifier.None && !spawned.Combo.HasChord,
            "Overdrive spawns must use mastered types only (no newest type, no modifiers).");

        var charge = _overdrive.Meter.Charge;
        await Kill();
        Check(_overdrive.Meter.Charge == charge, "Kills must not charge the meter during Overdrive.");
        await Until(() => Engine.TimeScale > 0.1);
        Check(Math.Abs(Engine.TimeScale - OverdriveMeter.TimeScale) < 1e-6, $"Hit-stop returned to {Engine.TimeScale}, not 0.6.");
        Check(Label().Text == "OVERDRIVE ×2", $"Active HUD shows '{Label().Text}'.");
    }

    private async Task CheckWrongKeyEnds()
    {
        await Until(() => _spawner.ActiveEnemies.Count > 0);
        // Through the real input path, with a key no visible enemy starts with (else smart targeting retargets).
        var wrong = Enum.GetValues<GameKey>().First(key => _spawner.ActiveEnemies.All(e => e.FirstKey != key));
        var action = wrong switch
        {
            GameKey.Up => "dir_up", GameKey.Down => "dir_down", GameKey.Left => "dir_left", GameKey.Right => "dir_right",
            GameKey.A => "act_a", GameKey.B => "act_b", GameKey.C => "act_c", _ => "act_d"
        };
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        await Frame();
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        await Until(() => !_overdrive.IsActive);
        Check(!_overdrive.IsActive && Engine.TimeScale == 1d && !_score.IsOverdriveActive, "A wrong key must end Overdrive.");
        Check(!_music.IsLowPassEnabled && HeroRim() < 0.2f, "Overdrive effects leaked after it ended.");
        await Wait(0.5);
        Check(_grade.Weight < 0.01f, $"Grade did not return to Night ({_grade.Weight}).");
    }

    private async Task CheckTimeout()
    {
        Fill();
        PressOverdrive();
        await Frame();
        Check(_overdrive.IsActive, "Overdrive did not restart.");
        // Eight real seconds pass in 4.8 s of game time at 0.6x.
        await Wait(4.6);
        Check(_overdrive.IsActive, "Overdrive ended early.");
        await Wait(0.4);
        Check(!_overdrive.IsActive && Engine.TimeScale == 1d, "Overdrive did not end after eight real seconds.");
    }

    private async Task CheckLastLifeAndExit()
    {
        _run.LoseLife();
        _run.LoseLife();
        await Wait(0.5);
        Check(_grade.Weight > 0.99f, "One life left must switch to the crimson grade.");
        Fill();
        PressOverdrive();
        await Frame();
        _game.QueueFree();
        await Frame();
        Check(Engine.TimeScale == 1d, $"Leaving the run leaked time scale {Engine.TimeScale}.");
    }

    private void Fill()
    {
        while (!_overdrive.Meter.IsFull)
        {
            _overdrive.Meter.RecordKill(OverdriveMeter.BigComboGlyphs);
        }

        _game.GetNode<RoninRumble.Ui.HudController>("DebugOverlay/Hud").SetOverdrive(1d, true, false);
    }

    private async Task Kill()
    {
        await Until(() => _spawner.ActiveEnemies.Count > 0);
        var enemy = _spawner.ActiveEnemies[0];
        foreach (var phase in enemy.Combo.ExpectedInputs())
        {
            foreach (var element in phase.Elements)
            {
                if (element is Chord chord)
                {
                    enemy.Feed(new InputFrame(chord.Keys.ToArray(), Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));
                }
                else
                {
                    Press(enemy, ((Tap)element).Key);
                }
            }
        }

        Check(!enemy.IsActive, "Kill failed.");
        await Frame();
    }

    private double Bar() => _game.GetNode<ProgressBar>("DebugOverlay/Hud/OverdriveBar").Value;

    private Label Label() => _game.GetNode<Label>("DebugOverlay/Hud/OverdriveLabel");

    private float HeroRim()
    {
        var mesh = (MeshInstance3D)_game.GetNode("Player").FindChildren("*", nameof(MeshInstance3D), true, false)[0];
        return (float)((ShaderMaterial)mesh.GetSurfaceOverrideMaterial(0)).GetShaderParameter("rim_strength");
    }

    private static void PressOverdrive()
    {
        Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = "overdrive", Pressed = false });
    }

    private static void Press(EnemyController enemy, GameKey key) =>
        enemy.Feed(new InputFrame(new[] { key }, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));

    private async Task Until(Func<bool> condition)
    {
        for (var frame = 0; frame < 3000 && !condition(); frame++)
        {
            await Frame();
        }

        Check(condition(), "Condition not met in time.");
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
