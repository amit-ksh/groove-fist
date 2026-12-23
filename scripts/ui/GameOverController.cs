using System;
using System.Collections.Generic;
using System.Text;
using Godot;
using GrooveFist.Audio;
using GrooveFist.Core;
using GrooveFist.Gameplay.Core;

namespace GrooveFist.Ui;

public partial class GameOverController : Control
{
    private Label _statsLabel = null!;
    private LineEdit _nameInput = null!;
    private Button _saveScoreButton = null!;
    private Button _retryButton = null!;
    private Button _menuButton = null!;
    private Label _statusLabel = null!;
    private Label _leaderboardLabel = null!;
    private SaveSystem _saveSystem = null!;
    private RunState? _runState;
    private long _seed;
    private int _survivedSeconds;
    private bool _scoreSaved;
    private bool _restarting;
    private RunSetup _setup = RunSetup.Default;
    private Control _nameRow = null!;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _statsLabel = GetNode<Label>("%StatsLabel");
        _nameInput = GetNode<LineEdit>("%NameInput");
        _saveScoreButton = GetNode<Button>("%SaveScoreButton");
        _retryButton = GetNode<Button>("%RetryButton");
        _menuButton = GetNode<Button>("%MenuButton");
        _statusLabel = GetNode<Label>("%StatusLabel");
        _leaderboardLabel = GetNode<Label>("%LeaderboardLabel");
        _nameRow = GetNode<Control>("%NameRow");
        _saveSystem = GetNode<SaveSystem>("/root/SaveSystem");
        GetNode<PanelContainer>("CenterContainer/Panel").AddThemeStyleboxOverride("panel", WithMargins(UiStyle.PanelStyle()));
        foreach (var button in new[] { _saveScoreButton, _retryButton, _menuButton })
        {
            UiStyle.StyleButton(button, 22);
        }

        UiStyle.AddGlow(GetNode<Label>("%Title"), UiStyle.Accent, 12);
        UiStyle.StyleLineEdit(_nameInput);
        _saveScoreButton.Pressed += SaveScore;
        _retryButton.Pressed += Retry;
        _menuButton.Pressed += ReturnToMenu;
        _nameInput.TextSubmitted += OnNameSubmitted;
        Hide();
    }

    private static StyleBoxFlat WithMargins(StyleBoxFlat style)
    {
        style.ContentMarginLeft = style.ContentMarginRight = 32;
        style.ContentMarginTop = 20;
        style.ContentMarginBottom = 24;
        return style;
    }

    public override void _ExitTree()
    {
        if (_saveScoreButton is not null)
        {
            _saveScoreButton.Pressed -= SaveScore;
        }

        if (_retryButton is not null)
        {
            _retryButton.Pressed -= Retry;
        }

        if (_menuButton is not null)
        {
            _menuButton.Pressed -= ReturnToMenu;
        }

        if (_nameInput is not null)
        {
            _nameInput.TextSubmitted -= OnNameSubmitted;
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!Visible || !inputEvent.IsActionPressed("retry") || inputEvent is InputEventKey { Echo: true })
        {
            return;
        }

        if (GetViewport().GuiGetFocusOwner() == _nameInput)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Retry();
    }

    public void Present(RunState runState, long seed, double elapsedSeconds)
    {
        _setup = GetNode<GameState>("/root/GameState").Setup;
        var board = _saveSystem.HighScores;
        var isNewHighScore = _setup.Ranked && runState.Score > 0 && (board.Count == 0 || runState.Score > board[0].Score);
        GetNode<Label>("%Title").Text = isNewHighScore ? "NEW HIGH SCORE!" : "GAME OVER";
        var music = GetNode<MusicDirector>("/root/MusicDirector");
        music.PlayGameOver();
        if (isNewHighScore)
        {
            music.PlayStinger(Stinger.NewHighScore);
        }

        _saveSystem.RecordRun(runState.Kills);
        _runState = runState;
        _seed = seed;
        _survivedSeconds = (int)Math.Max(0d, elapsedSeconds);
        _scoreSaved = false;
        _restarting = false;
        _nameInput.Editable = _setup.Ranked;
        _nameInput.Text = "PLAYER";
        _saveScoreButton.Disabled = !_setup.Ranked;
        _nameRow.Visible = _setup.Ranked;
        _statsLabel.Text =
            $"FINAL SCORE  {runState.Score:N0}\n" +
            $"BEST STREAK  {runState.BestStreak}\n" +
            $"ACCURACY  {runState.AccuracyPercent:0.0}%\n" +
            $"KILLS  {runState.Kills}\n" +
            $"TIME SURVIVED  {RunClock.Format(elapsedSeconds)}";
        _statusLabel.Text = _setup.Assisted
            ? "ASSISTED run: marked Assisted and not saved to the leaderboard."
            : "Save this score to the local top 10.";
        _retryButton.Text = $"RETRY  ({GetNode<GrooveFist.Inputs.DeviceGlyphService>("/root/DeviceGlyphs").LabelFor("retry")})";
        UpdateLeaderboard();
        Show();
        (_setup.Ranked ? _saveScoreButton : _retryButton).GrabFocus();
    }

    private void SaveScore()
    {
        if (_scoreSaved || _runState is null || !_setup.Ranked)
        {
            return;
        }

        try
        {
            var entry = new LeaderboardEntry(_nameInput.Text, _runState.Score, _survivedSeconds, _runState.BestStreak,
                DateTimeOffset.UtcNow, _seed, false);
            if (!_saveSystem.TrySubmitScore(entry))
            {
                _statusLabel.Text = "This score did not make the top 10.";
                return;
            }

            _scoreSaved = true;
            _nameInput.Editable = false;
            _saveScoreButton.Disabled = true;
            _statusLabel.Text = "SCORE SAVED";
            UpdateLeaderboard();
            _retryButton.GrabFocus();
        }
        catch (ArgumentException)
        {
            _statusLabel.Text = "Name must be 3 to 10 characters.";
            _nameInput.GrabFocus();
        }
    }

    private void OnNameSubmitted(string text) => SaveScore();

    private void UpdateLeaderboard()
    {
        var entries = _saveSystem.HighScores;
        const string title = "LOCAL TOP 10";
        if (entries.Count == 0)
        {
            _leaderboardLabel.Text = $"{title}\nNo saved scores yet.";
            return;
        }

        var builder = new StringBuilder(title).AppendLine();
        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            builder.Append(index + 1)
                .Append(". ")
                .Append(entry.Name)
                .Append("  ")
                .Append(entry.Score.ToString("N0"))
                .Append("  ")
                .Append(RunClock.Format(entry.SurvivedSeconds, true))
                .AppendLine();
        }

        _leaderboardLabel.Text = builder.ToString().TrimEnd();
    }

    private void Retry()
    {
        if (_restarting)
        {
            return;
        }

        _restarting = true;
        GetTree().Paused = false;
        var state = GetNode<GameState>("/root/GameState");
        state.IsPaused = false;
        state.Setup = state.Setup.ForRetry();
        GetTree().ReloadCurrentScene();
    }

    private void ReturnToMenu()
    {
        GetTree().Paused = false;
        GetNode<GameState>("/root/GameState").IsPaused = false;
        GetTree().ChangeSceneToFile("res://scenes/main/Main.tscn");
    }
}