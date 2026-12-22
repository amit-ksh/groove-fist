using System;
using System.Text;
using Godot;
using PulseRonin.Audio;
using PulseRonin.Core;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Ui;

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
    private bool _scoreSaved;
    private bool _restarting;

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
        _saveSystem = GetNode<SaveSystem>("/root/SaveSystem");
        _saveScoreButton.Pressed += SaveScore;
        _retryButton.Pressed += Retry;
        _menuButton.Pressed += ReturnToMenu;
        _nameInput.TextSubmitted += OnNameSubmitted;
        Hide();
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
        var scores = _saveSystem.HighScores;
        var isNewHighScore = runState.Score > 0 && (scores.Count == 0 || runState.Score > scores[0].Score);
        GetNode<Label>("%Title").Text = isNewHighScore ? "NEW HIGH SCORE!" : "GAME OVER";
        var music = GetNode<MusicDirector>("/root/MusicDirector");
        music.PlayGameOver();
        if (isNewHighScore)
        {
            music.PlayStinger(Stinger.NewHighScore);
        }

        _runState = runState;
        _seed = seed;
        _scoreSaved = false;
        _restarting = false;
        _nameInput.Editable = true;
        _nameInput.Text = "RONIN";
        _saveScoreButton.Disabled = false;
        var timeSurvived = TimeSpan.FromSeconds(Math.Max(0d, elapsedSeconds)).ToString(@"m\:ss");
        _statsLabel.Text =
            $"FINAL SCORE  {runState.Score:N0}\n" +
            $"BEST STREAK  {runState.BestStreak}\n" +
            $"TIER REACHED  {runState.TierReached}\n" +
            $"ACCURACY  {runState.AccuracyPercent:0.0}%\n" +
            $"KILLS  {runState.Kills}\n" +
            $"TIME SURVIVED  {timeSurvived}";
        _statusLabel.Text = "Save this score to the local top 10.";
        UpdateLeaderboard();
        Show();
        _saveScoreButton.GrabFocus();
    }

    private void SaveScore()
    {
        if (_scoreSaved || _runState is null)
        {
            return;
        }

        try
        {
            if (!_saveSystem.TrySubmitScore(
                    _nameInput.Text,
                    _runState.Score,
                    _runState.TierReached,
                    _runState.BestStreak,
                    _seed))
            {
                _statusLabel.Text = "This score did not make the local top 10.";
                return;
            }

            _scoreSaved = true;
            _nameInput.Editable = false;
            _saveScoreButton.Disabled = true;
            _statusLabel.Text = "SCORE SAVED";
            UpdateLeaderboard();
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
        if (entries.Count == 0)
        {
            _leaderboardLabel.Text = "LOCAL TOP 10\nNo saved scores yet.";
            return;
        }

        var builder = new StringBuilder("LOCAL TOP 10\n");
        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            builder.Append(index + 1)
                .Append(". ")
                .Append(entry.Name)
                .Append("  ")
                .Append(entry.Score.ToString("N0"))
                .Append("  T")
                .Append(entry.Tier)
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
        GetNode<GameState>("/root/GameState").IsPaused = false;
        GetTree().ReloadCurrentScene();
    }

    private void ReturnToMenu()
    {
        GetTree().Paused = false;
        GetNode<GameState>("/root/GameState").IsPaused = false;
        GetTree().ChangeSceneToFile("res://scenes/main/Main.tscn");
    }
}