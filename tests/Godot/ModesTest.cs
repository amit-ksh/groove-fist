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

public partial class ModesTest : Node
{
    private GameState _state = null!;
    private SaveSystem _save = null!;

    public override async void _Ready()
    {
        try
        {
            _state = GetNode<GameState>("/root/GameState");
            _save = GetNode<SaveSystem>("/root/SaveSystem");
            Check(!_save.TutorialDone && _save.HighScores.Count == 0, "Scene tests must start from an empty save.");
            await CheckTutorial();
            await CheckCountdown();
            await CheckPractice();
            await CheckDaily();
            _state.Setup = RunSetup.Default;
            GD.Print("PASS: tutorial lessons and handover, countdown, held practice clock, daily seed and boards.");
            _state.Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            _state.Quit(1);
        }
    }

    private async Task CheckTutorial()
    {
        var (game, spawner) = await Start(RunSetup.Tutorial());
        var tutorial = game.GetNode<TutorialDirector>("Tutorial");
        var hint = game.GetNode<Label>("DebugOverlay/Hud/HintLabel");
        var run = _state.CurrentRun;
        Check(tutorial.IsActive && hint.Visible && hint.Text.Contains("1/3"), $"Lesson 1 missing: '{hint.Text}'.");
        var first = await Next(spawner);
        Check(first.Combo.Phases[0].Elements.SequenceEqual(new ComboElement[] { new Tap(GameKey.A) }), "Lesson 1 is a single ○.");
        Check(first.GlobalPosition.Z < -10f, "Lessons come from the north edge.");
        Clear(first);

        var second = await Next(spawner);
        Check(hint.Text.Contains("2/3") && second.Combo.GlyphCount == 2, "Lesson 2 is ← then ○.");
        await Until(() => !second.IsActive, 3000);
        Check(run.Lives == RunState.StartingLives, "The tutorial must not cost lives.");
        var retry = await Next(spawner);
        Check(tutorial.Lesson == 1 && retry.Combo.GlyphCount == 2, "A lesson that reaches the hero must restart.");
        Clear(retry);

        var third = await Next(spawner);
        Check(third.Combo.HasChord && hint.Text.Contains("3/3"), "Lesson 3 is a chord.");
        Clear(third);
        Check(_save.TutorialDone && hint.Text.Contains("ready"), "Finishing must mark the tutorial done.");
        Check(_state.Setup.Mode == GameMode.Endless && _state.Setup.Countdown, "The tutorial hands over to Endless.");
        game.QueueFree();
        await Frame();
    }

    private async Task CheckCountdown()
    {
        var (game, spawner) = await Start(RunSetup.Endless());
        var label = game.GetNode("CountdownLayer/Countdown").GetChild<Label>(0);
        var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
        Check(label.Text == "3" && director.Held, "The countdown must open on 3 and hold the difficulty clock.");
        await Wait(2.9);
        Check(spawner.ActiveEnemies.Count == 0, "Nothing may spawn during the countdown.");
        await Wait(0.3);
        Check(label.Text == "GO!" && !director.Held, "GO! must release the clock.");
        await Until(() => spawner.ActiveEnemies.Count > 0, 600);
        game.QueueFree();
        await Frame();
    }

    private async Task CheckPractice()
    {
        var (game, _) = await Start(RunSetup.Practice(4) with { Countdown = false });
        var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
        var run = _state.CurrentRun;
        Check(director.Elapsed == 240d && director.Held, "Practice must start held at the chosen minute.");
        await Wait(2);
        Check(director.Elapsed == 240d, "Practice must never advance the difficulty clock.");
        while (!run.IsGameOver)
        {
            run.LoseLife();
        }

        await Frame();
        Check(game.GetNode<Control>("GameOverLayer/GameOver/CenterContainer/Panel/Content/NameRow").Visible == false &&
              game.GetNode<Button>("GameOverLayer/GameOver/CenterContainer/Panel/Content/ButtonRow/SaveScoreButton").Disabled &&
              game.GetNode<Label>("GameOverLayer/GameOver/CenterContainer/Panel/Content/StatusLabel").Text.StartsWith("Practice", StringComparison.Ordinal),
            "Practice Game Over must not offer saving.");
        GetTree().Paused = false;
        game.QueueFree();
        await Frame();
    }

    private async Task CheckDaily()
    {
        var today = SaveSystem.UtcToday;
        var (game, spawner) = await Start(RunSetup.Daily(today, true) with { Countdown = false });
        Check(spawner.Seed == DailySeed.For(today), "Daily runs must use today's seed.");
        var run = _state.CurrentRun;
        Clear(await Next(spawner));
        while (!run.IsGameOver)
        {
            run.LoseLife();
        }

        await Frame();
        var over = "GameOverLayer/GameOver/CenterContainer/Panel/Content";
        Check(game.GetNode<Label>($"{over}/StatusLabel").Text.StartsWith("First Daily", StringComparison.Ordinal), "Daily status missing.");
        game.GetNode<Button>($"{over}/ButtonRow/SaveScoreButton").EmitSignal(BaseButton.SignalName.Pressed);
        Check(_save.DailyScores(today).Count == 1 && _save.HighScores.Count == 0, "A Daily score belongs on the Daily board only.");
        Check(_save.Runs >= 2, "Runs must be counted at Game Over.");
        GetTree().Paused = false;
        game.QueueFree();
        await Frame();
    }

    private async Task<(Node Game, EnemySpawner Spawner)> Start(RunSetup setup)
    {
        _state.Setup = setup;
        var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
        AddChild(game);
        await Frame();
        return (game, game.GetNode<EnemySpawner>("EnemySpawner"));
    }

    private static void Clear(EnemyController enemy)
    {
        foreach (var element in enemy.Combo.ExpectedInputs()[0].Elements)
        {
            var keys = element is Chord chord ? chord.Keys.ToArray() : new[] { ((Tap)element).Key };
            enemy.Feed(new InputFrame(keys, Array.Empty<GameKey>(), Time.GetTicksUsec() / 1_000_000d));
        }

        Check(!enemy.IsActive, "Clear failed.");
    }

    private async Task<EnemyController> Next(EnemySpawner spawner)
    {
        // An enemy that reached the hero lingers for its follow-through; the lesson is the live one.
        await Until(() => spawner.ActiveEnemies.Any(e => e.IsActive), 2000);
        return spawner.ActiveEnemies.First(e => e.IsActive);
    }

    private async Task Until(Func<bool> condition, int frames)
    {
        for (var frame = 0; frame < frames && !condition(); frame++)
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
