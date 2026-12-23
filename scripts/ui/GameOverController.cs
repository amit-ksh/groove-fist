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
    private LineEdit _passwordInput = null!;
    private Label _passwordLabel = null!;
    private GameState _gameState = null!;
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
        _passwordInput = GetNode<LineEdit>("%PasswordInput");
        _passwordLabel = GetNode<Label>("%PasswordLabel");
        _gameState = GetNode<GameState>("/root/GameState");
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
        UiStyle.StyleLineEdit(_passwordInput);
        _saveScoreButton.Pressed += SaveScore;
        _retryButton.Pressed += Retry;
        _menuButton.Pressed += ReturnToMenu;
        _nameInput.TextSubmitted += OnNameSubmitted;
        _nameInput.TextChanged += OnNameChanged;
        _passwordInput.TextSubmitted += OnPasswordSubmitted;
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
            _nameInput.TextChanged -= OnNameChanged;
        }

        if (_passwordInput is not null)
        {
            _passwordInput.TextSubmitted -= OnPasswordSubmitted;
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!Visible || !inputEvent.IsActionPressed("retry") || inputEvent is InputEventKey { Echo: true })
        {
            return;
        }

        if (GetViewport().GuiGetFocusOwner() is LineEdit)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Retry();
    }

    public void Present(RunState runState, long seed, double elapsedSeconds)
    {
        _setup = _gameState.Setup;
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
        _nameInput.Editable = _passwordInput.Editable = _setup.Ranked;
        _nameInput.Text = _gameState.SignedInPlayer ?? _saveSystem.LastPlayer ?? string.Empty;
        _passwordInput.Text = string.Empty;
        _saveScoreButton.Disabled = !_setup.Ranked;
        _nameRow.Visible = _setup.Ranked;
        _statsLabel.Text =
            $"FINAL SCORE  {runState.Score:N0}\n" +
            $"BEST STREAK  {runState.BestStreak}\n" +
            $"ACCURACY  {runState.AccuracyPercent:0.0}%\n" +
            $"KILLS  {runState.Kills}\n" +
            $"TIME SURVIVED  {RunClock.Format(elapsedSeconds)}";
        if (_setup.Ranked)
        {
            UpdateLogin();
        }
        else
        {
            Status(_setup.Assisted ? "ASSISTED run: marked Assisted and not saved to the leaderboard." : "This run is not ranked.");
        }

        _retryButton.Text = $"RETRY  ({GetNode<GrooveFist.Inputs.DeviceGlyphService>("/root/DeviceGlyphs").LabelFor("retry")})";
        UpdateLeaderboard();
        Show();
        FocusNextField();
    }

    private enum Login
    {
        InvalidName,
        SignedIn,
        Existing,
        New
    }

    /// <summary>Step 34: a taken name asks for its password, a new one asks the player to create one.</summary>
    private Login CurrentLogin()
    {
        var name = PlayerAccounts.NormalizeName(_nameInput.Text);
        var registered = _saveSystem.FindPlayer(name);
        return name is null ? Login.InvalidName
            : registered is not null && string.Equals(registered, _gameState.SignedInPlayer, StringComparison.OrdinalIgnoreCase) ? Login.SignedIn
            : registered is not null ? Login.Existing
            : Login.New;
    }

    private void UpdateLogin()
    {
        var login = CurrentLogin();
        var name = PlayerAccounts.NormalizeName(_nameInput.Text);
        _passwordLabel.Visible = _passwordInput.Visible = login is Login.Existing or Login.New;
        _passwordLabel.Text = login == Login.New
            ? $"CREATE A PASSWORD ({PlayerAccounts.MinPasswordLength}-{PlayerAccounts.MaxPasswordLength} CHARACTERS)"
            : "PASSWORD";
        Status(login switch
        {
            Login.InvalidName => "Enter a player name to save this score.",
            Login.SignedIn => $"Signed in as {_saveSystem.FindPlayer(name)}. Save to the local top 10.",
            Login.Existing => $"{_saveSystem.FindPlayer(name)} is taken: enter its password.",
            _ => $"New player: create a password to claim {name}."
        });
    }

    private void FocusNextField()
    {
        if (!_setup.Ranked || _scoreSaved)
        {
            _retryButton.GrabFocus();
        }
        else if (CurrentLogin() == Login.InvalidName)
        {
            _nameInput.GrabFocus();
        }
        else if (_passwordInput.Visible && _passwordInput.Text.Length == 0)
        {
            _passwordInput.GrabFocus();
        }
        else
        {
            _saveScoreButton.GrabFocus();
        }
    }

    private void Status(string text, bool error = false)
    {
        _statusLabel.Text = text;
        _statusLabel.AddThemeColorOverride("font_color", error ? UiStyle.Pink : UiStyle.Cyan);
    }

    /// <summary>Checks or claims the name; returns the registered display name, or null with the reason shown.</summary>
    private string? SignIn()
    {
        var name = PlayerAccounts.NormalizeName(_nameInput.Text);
        switch (CurrentLogin())
        {
            case Login.InvalidName:
                Status("Name must be 3 to 10 characters.", true);
                _nameInput.GrabFocus();
                return null;
            case Login.SignedIn:
                return _saveSystem.FindPlayer(name);
            case Login.Existing:
                if (_saveSystem.VerifyPlayer(name, _passwordInput.Text))
                {
                    return _saveSystem.FindPlayer(name);
                }

                Status($"Wrong password for {_saveSystem.FindPlayer(name)}.", true);
                _passwordInput.Clear();
                _passwordInput.GrabFocus();
                return null;
            default:
                switch (_saveSystem.RegisterPlayer(name, _passwordInput.Text))
                {
                    case RegisterResult.Created:
                        return _saveSystem.FindPlayer(name);
                    case RegisterResult.InvalidPassword:
                        Status($"Password must be {PlayerAccounts.MinPasswordLength} to {PlayerAccounts.MaxPasswordLength} characters.", true);
                        _passwordInput.GrabFocus();
                        return null;
                    default:
                        Status("Could not save the new player. Check the disk and try again.", true);
                        return null;
                }
        }
    }

    private void SaveScore()
    {
        if (_scoreSaved || _runState is null || !_setup.Ranked)
        {
            return;
        }

        if (SignIn() is not { } player)
        {
            return;
        }

        _gameState.SignedInPlayer = player;
        _saveSystem.SetLastPlayer(player);
        _nameInput.Text = player;
        _passwordInput.Text = string.Empty;
        _passwordLabel.Hide();
        _passwordInput.Hide();
        _nameInput.Editable = false;
        // The name is already validated by SignIn, so the entry cannot throw.
        var entry = new LeaderboardEntry(player, _runState.Score, _survivedSeconds, _runState.BestStreak,
            DateTimeOffset.UtcNow, _seed, false);
        _scoreSaved = true;
        _saveScoreButton.Disabled = true;
        Status(_saveSystem.TrySubmitScore(entry)
            ? $"SCORE SAVED FOR {player.ToUpperInvariant()}"
            : $"Signed in as {player}. This score did not make the top 10.");
        UpdateLeaderboard();
        _retryButton.GrabFocus();
    }

    /// <summary>Enter on the name moves on to the password when one is needed, otherwise saves.</summary>
    private void OnNameSubmitted(string text)
    {
        if (_passwordInput.Visible && _passwordInput.Text.Length == 0)
        {
            _passwordInput.GrabFocus();
            return;
        }

        SaveScore();
    }

    private void OnPasswordSubmitted(string text) => SaveScore();

    private void OnNameChanged(string text)
    {
        _passwordInput.Text = string.Empty;
        UpdateLogin();
    }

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