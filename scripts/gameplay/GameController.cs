using System;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;
using RoninRumble.Ui;

namespace RoninRumble.Gameplay;

/// <summary>
/// The rhythm loop (GDD 3–5): each press strikes the lane its keys point to, timed from when the key went down. The
/// enemy in that lane arriving nearest the press is judged; nothing within the Good window is a miss.
/// </summary>
public partial class GameController : Node
{
    private InputBuffer _inputBuffer = null!;
    private EnemySpawner _enemySpawner = null!;
    private DifficultyDirector _difficultyDirector = null!;
    private RhythmConductor _conductor = null!;
    private ScoreManager _scoreManager = null!;
    private LivesManager _livesManager = null!;
    private HudController _hud = null!;
    private GameOverController _gameOver = null!;
    private Events _events = null!;
    private GameState _gameState = null!;
    private RunState _runState = null!;
    private HeroAnimator _player = null!;
    private Tween? _dashTween;
    private Vector3 _playerHomePosition;
    private double _elapsedRunSeconds;
    private bool _gameOverShown;
    private int _displayedLives = RunState.StartingLives;

    /// <summary>A strike landed: the enemy, its judgement, and whether it was the last hit.</summary>
    public event Action<EnemyController, Judgment, bool>? Struck;

    /// <summary>A strike found nothing in its window (the lane, if the keys named one).</summary>
    public event Action<int?>? Missed;

    public int LivesRemaining => _runState.Lives;
    public int ActiveEnemyCount => _enemySpawner.ActiveEnemies.Count;

    public override void _Ready()
    {
        _inputBuffer = GetNode<InputBuffer>("%InputBuffer");
        _enemySpawner = GetNode<EnemySpawner>("%EnemySpawner");
        _difficultyDirector = GetNode<DifficultyDirector>("%DifficultyDirector");
        _conductor = GetNode<RhythmConductor>("%Conductor");
        _scoreManager = GetNode<ScoreManager>("%ScoreManager");
        _livesManager = GetNode<LivesManager>("%LivesManager");
        _hud = GetNode<HudController>("%Hud");
        _gameOver = GetNode<GameOverController>("%GameOver");
        _player = GetNode<HeroAnimator>("%Player");
        _events = GetNode<Events>("/root/Events");
        _gameState = GetNode<GameState>("/root/GameState");
        _runState = _gameState.BeginRun(_enemySpawner.Seed);
        _scoreManager.Initialize(_runState);
        _livesManager.Initialize(_runState);
        GetNode<OverdriveController>("%Overdrive").Initialize(_runState);
        _playerHomePosition = _player.GlobalPosition;
        _inputBuffer.FrameEmitted += OnInputFrameEmitted;
        _enemySpawner.EnemyDefeated += OnEnemyDefeated;
        _runState.Changed += PublishRunStateChanged;
        _runState.MilestoneReached += _events.PublishStreakMilestone;
        _events.RunStateChanged += OnRunStateChanged;
        _events.GameOver += OnGameOver;
        _hud.UpdateRunState(_runState);
        _hud.SetWave(_difficultyDirector.CurrentWave, (int)(_difficultyDirector.WaveProgress * 100d));
    }

    public override void _ExitTree()
    {
        if (_inputBuffer is not null)
        {
            _inputBuffer.FrameEmitted -= OnInputFrameEmitted;
        }

        if (_enemySpawner is not null)
        {
            _enemySpawner.EnemyDefeated -= OnEnemyDefeated;
        }

        if (_runState is not null)
        {
            _runState.Changed -= PublishRunStateChanged;
            _runState.MilestoneReached -= _events.PublishStreakMilestone;
        }

        if (_events is not null)
        {
            _events.RunStateChanged -= OnRunStateChanged;
            _events.GameOver -= OnGameOver;
        }
    }

    public override void _Process(double delta)
    {
        if (!_runState.IsGameOver)
        {
            _elapsedRunSeconds += delta;
        }
    }

    /// <summary>Judges a press of <paramref name="keys"/> made at <paramref name="pressTime"/> on the conductor's clock.</summary>
    public Judgment Strike(System.Collections.Generic.IReadOnlyList<GameKey> keys, double pressTime)
    {
        if (_runState.IsGameOver || !_conductor.Running)
        {
            return Judgment.Miss;
        }

        var lane = Lanes.FromKeys(keys);
        var enemy = lane is { } value ? _enemySpawner.FindInLane(value, pressTime) : null;
        var judgment = enemy is null ? Judgment.Miss : Judge.Of(enemy.OffsetFrom(pressTime), _enemySpawner.WindowScale);
        if (enemy is null || judgment == Judgment.Miss)
        {
            _runState.RecordMiss();
            _hud.ShowJudgment(Judgment.Miss);
            Missed?.Invoke(lane);
            return Judgment.Miss;
        }

        if (enemy.IsDecoy)
        {
            // GDD 7: striking a Phantom is a miss; it walks on and passes regardless.
            _runState.RecordDecoyStruck();
            _hud.ShowJudgment(Judgment.Miss);
            _player.Strike(enemy.GlobalPosition, false);
            Missed?.Invoke(lane);
            return Judgment.Miss;
        }

        _scoreManager.RecordHit(judgment);
        _hud.ShowJudgment(judgment);
        var position = enemy.GlobalPosition;
        _player.Strike(position, Lanes.IsDiagonal(enemy.Lane));
        StartPlayerDash(position);
        _enemySpawner.Strike(enemy);
        Struck?.Invoke(enemy, judgment, !enemy.IsActive);
        return judgment;
    }

    private void OnInputFrameEmitted(InputFrame emittedFrame)
    {
        var realNow = Time.GetTicksUsec() / 1_000_000.0;
        while (_inputBuffer.TryDequeue(realNow, out var frame))
        {
            if (frame.Pressed.Count > 0)
            {
                Strike(frame.Pressed, _conductor.GameTimeAt(frame.Timestamp));
            }
        }
    }

    private void OnEnemyDefeated(EnemyController enemy) => _runState.RecordKill();

    private void OnRunStateChanged(RunState runState)
    {
        if (runState.Lives < _displayedLives && !runState.IsGameOver)
        {
            _player.PlayHit();
        }

        _displayedLives = runState.Lives;
        _hud.UpdateRunState(runState);
        if (runState.IsGameOver)
        {
            _enemySpawner.SetSpawningEnabled(false);
        }
    }

    private void PublishRunStateChanged() => _events.PublishRunStateChanged(_runState);

    private void OnGameOver(RunState runState)
    {
        if (_gameOverShown)
        {
            return;
        }

        _gameOverShown = true;
        _player.PlayDeath();
        _enemySpawner.SetSpawningEnabled(false);
        _gameOver.Present(runState, _gameState.Seed, _elapsedRunSeconds);
        _gameState.IsPaused = true;
        GetTree().Paused = true;
    }

    /// <summary>The hero lunges to the ring edge, slashes and springs back to the centre.</summary>
    private void StartPlayerDash(Vector3 enemyPosition)
    {
        var toward = enemyPosition - _playerHomePosition;
        toward.Y = 0f;
        var reach = _playerHomePosition + toward.LimitLength(EnemyController.RingRadius - 0.6f);
        _dashTween?.Kill();
        _dashTween = CreateTween();
        _dashTween.TweenProperty(_player, "global_position", reach, 0.09)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _dashTween.TweenProperty(_player, "global_position", _playerHomePosition, 0.16)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.In);
    }
}
