using System.Collections.Generic;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Core;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;
using RoninRumble.Ui;

namespace RoninRumble.Gameplay;

public partial class GameController : Node
{
    private const double DashOutSeconds = 0.06;
    private const double DashBackSeconds = 0.09;
    private const float MaxLungeMetres = 2.5f;
    private readonly List<TargetSelector.Candidate> _candidates = new();
    private InputBuffer _inputBuffer = null!;
    private EnemySpawner _enemySpawner = null!;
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
    private EnemyController? _target;
    private double _elapsedRunSeconds;
    private bool _gameOverShown;
    private bool _lockedOn;
    private int _displayedLives = RunState.StartingLives;

    public event System.Action? MissedWithoutTarget;

    public int LivesRemaining => _runState.Lives;
    public int ActiveEnemyCount => _enemySpawner.ActiveEnemies.Count;

    public override void _Ready()
    {
        _inputBuffer = GetNode<InputBuffer>("%InputBuffer");
        _enemySpawner = GetNode<EnemySpawner>("%EnemySpawner");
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
        _enemySpawner.EnemyRemoved += OnEnemyRemoved;
        _enemySpawner.EnemyDefeated += OnEnemyDefeated;
        _runState.Changed += PublishRunStateChanged;
        _runState.MilestoneReached += _events.PublishStreakMilestone;
        _events.RunStateChanged += OnRunStateChanged;
        _events.StreakMilestoneReached += OnStreakMilestoneReached;
        _events.GameOver += OnGameOver;
        _hud.UpdateRunState(_runState);
    }

    public override void _ExitTree()
    {
        if (_inputBuffer is not null)
        {
            _inputBuffer.FrameEmitted -= OnInputFrameEmitted;
        }

        if (_enemySpawner is not null)
        {
            _enemySpawner.EnemyRemoved -= OnEnemyRemoved;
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
            _events.StreakMilestoneReached -= OnStreakMilestoneReached;
            _events.GameOver -= OnGameOver;
        }
    }

    public override void _Process(double delta)
    {
        if (_runState.IsGameOver)
        {
            return;
        }

        _elapsedRunSeconds += delta;
        if (_target?.HasStartedCombo != true && !_lockedOn)
        {
            SelectTarget(null);
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (_runState.IsGameOver || !inputEvent.IsActionPressed("lock_on") || inputEvent is InputEventKey { Echo: true })
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        CollectCandidates();
        var currentId = _target is { IsActive: true } ? _target.Id : (int?)null;
        if (TargetSelector.NextClockwise(_candidates, currentId) is { } id && FindEnemy(id) is { } enemy)
        {
            SetTarget(enemy);
            _lockedOn = true;
        }
    }

    private void OnInputFrameEmitted(InputFrame emittedFrame)
    {
        while (_inputBuffer.TryDequeue(Time.GetTicksUsec() / 1_000_000.0, out var frame))
        {
            ProcessInputFrame(frame);
        }
    }

    private void ProcessInputFrame(InputFrame frame)
    {
        if (_runState.IsGameOver)
        {
            return;
        }

        GameKey? firstPressedKey = frame.Pressed.Count == 0 ? null : frame.Pressed[0];
        SelectTarget(firstPressedKey);
        var result = _target?.Feed(frame) ?? MatchResult.Failed;
        if (frame.Pressed.Count > 0)
        {
            _runState.RecordInput(result != MatchResult.Failed);
            if (result == MatchResult.Failed && _target is null)
            {
                MissedWithoutTarget?.Invoke();
            }
        }
    }

    private void SelectTarget(GameKey? firstPressedKey)
    {
        CollectCandidates();
        var currentTargetId = _target is { IsActive: true } ? _target.Id : (int?)null;
        var isLocked = _target?.HasStartedCombo == true || _lockedOn && currentTargetId is not null;
        var targetId = TargetSelector.Select(_candidates, currentTargetId, firstPressedKey, isLocked);
        var target = targetId is { } id ? FindEnemy(id) : null;
        SetTarget(target);
    }

    private void CollectCandidates()
    {
        _candidates.Clear();
        var enemies = _enemySpawner.ActiveEnemies;
        for (var index = 0; index < enemies.Count; index++)
        {
            var enemy = enemies[index];
            if (!enemy.IsActive)
            {
                continue;
            }

            // From the hero's home spot, so a lunge in flight never changes which enemy is nearest.
            var displacement = enemy.GlobalPosition - _playerHomePosition;
            displacement.Y = 0f;
            // Clockwise as seen from the camera, which looks north (-Z): 0 = up, tau/4 = right.
            var angle = Mathf.PosMod(Mathf.Atan2(displacement.X, -displacement.Z), Mathf.Tau);
            _candidates.Add(new TargetSelector.Candidate(
                enemy.Id, displacement.LengthSquared(), enemy.FirstKey, true, enemy.IsDecoy, angle));
        }
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        _player.Strike(enemy.GlobalPosition, enemy.Combo.HasChord);
        StartPlayerDash(enemy.GlobalPosition);
    }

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

    private void OnStreakMilestoneReached(int streak) => GD.Print($"Streak milestone: {streak}");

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

    private void OnEnemyRemoved(EnemyController enemy)
    {
        if (_target == enemy)
        {
            _lockedOn = false;
            SetTarget(null);
        }
    }

    private void SetTarget(EnemyController? enemy)
    {
        if (_target == enemy)
        {
            return;
        }

        _target?.SetTargeted(false);
        _target = enemy;
        _target?.SetTargeted(true);
        if (_target is not null)
        {
            _player.FaceToward(_target.GlobalPosition);
        }
    }

    private EnemyController? FindEnemy(int id)
    {
        var enemies = _enemySpawner.ActiveEnemies;
        for (var index = 0; index < enemies.Count; index++)
        {
            if (enemies[index].Id == id && enemies[index].IsActive)
            {
                return enemies[index];
            }
        }

        return null;
    }

    /// <summary>A quick lunge to the kill and back (0.15 s), short enough that rapid kills chain without lag.</summary>
    private void StartPlayerDash(Vector3 enemyPosition)
    {
        _dashTween?.Kill();
        var toEnemy = enemyPosition - _playerHomePosition;
        toEnemy.Y = 0f;
        var lunge = _playerHomePosition + toEnemy.LimitLength(MaxLungeMetres);
        _dashTween = CreateTween();
        _dashTween.TweenProperty(_player, "global_position", lunge, DashOutSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _dashTween.TweenProperty(_player, "global_position", _playerHomePosition, DashBackSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.In);
    }
}