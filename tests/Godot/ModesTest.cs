using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using GrooveFist.Combos;
using GrooveFist.Core;
using GrooveFist.Gameplay;
using GrooveFist.Gameplay.Core;
using GrooveFist.Inputs;

namespace GrooveFist.Tests;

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
            await CheckGameOverSave();
            _state.Setup = RunSetup.Default;
            GD.Print("PASS: tutorial lessons and handover, countdown, Game Over login (new name, signed in, wrong and right password) and save to the top 10.");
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

    private async Task CheckGameOverSave()
    {
        const string over = "GameOverLayer/GameOver/CenterContainer/Panel/Content";
        // A new name: one press saves the score and adds the player.
        var (game, nodes) = await EndRun();
        Check(nodes.Name.Text.Length == 0 && game.GetNode<Control>($"{over}/NameRow").Visible, "A first Game Over asks for a name.");
        Check(game.FindChild("PasswordInput", true, false) is null, "There is no password field any more.");
        nodes.Name.Text = "Tester";
        nodes.Name.EmitSignal(LineEdit.SignalName.TextChanged, nodes.Name.Text);
        Check(nodes.Status.Text.StartsWith("New player", StringComparison.Ordinal), $"A new name must say so, not '{nodes.Status.Text}'.");
        nodes.Save.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_save.FindPlayer("TESTER") == "Tester" && _state.SessionPlayer == "Tester", "Saving must add the player.");
        Check(_save.HighScores.Count == 1 && _save.HighScores[0].Name == "Tester", "The score must reach the top 10 under the name.");
        Check(_save.Runs == 1, "The run must be counted at Game Over.");
        await Close(game);

        // The same session: the name is pre-filled and saves without a confirmation.
        (game, nodes) = await EndRun();
        Check(nodes.Name.Text == "Tester" && nodes.Status.Text.StartsWith("Playing as Tester", StringComparison.Ordinal), "This session's player is not asked again.");
        nodes.Save.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_save.HighScores.Count == 2, "This session's player saves in one press.");
        await Close(game);

        // A later session: the name exists, so the first press asks to confirm and only the second saves.
        _state.SessionPlayer = null;
        (game, nodes) = await EndRun();
        nodes.Name.Text = "tester";
        nodes.Name.EmitSignal(LineEdit.SignalName.TextChanged, nodes.Name.Text);
        Check(nodes.Status.Text.StartsWith("Tester already exists", StringComparison.Ordinal), $"An existing name must say so, not '{nodes.Status.Text}'.");
        nodes.Save.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_save.HighScores.Count == 2 && nodes.Save.Text == "YES, SAVE", "An existing name must confirm before saving.");
        nodes.Save.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_save.HighScores.Count == 3 && _save.HighScores.All(entry => entry.Name == "Tester") && _state.SessionPlayer == "Tester",
            "Confirming saves to the existing player under its saved casing.");
        await Close(game);
        var file = Godot.FileAccess.GetFileAsString(SaveFilePath());
        Check(file.Contains("\"players\"", StringComparison.Ordinal) && !file.Contains("hash", StringComparison.Ordinal), "The save keeps names only.");
    }

    private sealed record GameOverNodes(LineEdit Name, Label Status, Button Save);

    private async Task<(Node Game, GameOverNodes Nodes)> EndRun()
    {
        var (game, spawner) = await Start(RunSetup.Endless() with { Countdown = false });
        var run = _state.CurrentRun;
        Clear(await Next(spawner));
        while (!run.IsGameOver)
        {
            run.LoseLife();
        }

        await Frame();
        return (game, new GameOverNodes(game.GetNode<LineEdit>("GameOverLayer/GameOver/%NameInput"),
            game.GetNode<Label>("GameOverLayer/GameOver/%StatusLabel"), game.GetNode<Button>("GameOverLayer/GameOver/%SaveScoreButton")));
    }

    private async Task Close(Node game)
    {
        GetTree().Paused = false;
        game.QueueFree();
        await Frame();
    }

    private static string SaveFilePath() =>
        OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith("save=", StringComparison.Ordinal))?[5..] ?? "user://save.json";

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
