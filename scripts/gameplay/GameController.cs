using System;
using System.Collections.Generic;
using Godot;
using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;
using PulseRonin.Inputs;

namespace PulseRonin.Gameplay;

public partial class GameController : Node
{
    private const int StartingLives = 3;

    private readonly List<TargetSelector.Candidate> _candidates = new();
    private InputBuffer _inputBuffer = null!;
    private EnemySpawner _enemySpawner = null!;
    private Node3D _player = null!;
    private Label _livesLabel = null!;
    private Tween? _dashTween;
    private Vector3 _playerHomePosition;
    private EnemyController? _target;
    private int _lives = StartingLives;

    public int LivesRemaining => _lives;
    public int ActiveEnemyCount => _enemySpawner.ActiveEnemies.Count;

    public override void _Ready()
    {
        _inputBuffer = GetNode<InputBuffer>("%InputBuffer");
        _enemySpawner = GetNode<EnemySpawner>("%EnemySpawner");
        _player = GetNode<Node3D>("%Player");
        _livesLabel = GetNode<Label>("%LivesLabel");
        _playerHomePosition = _player.GlobalPosition;
        _inputBuffer.FrameEmitted += OnInputFrameEmitted;
        _enemySpawner.EnemyRemoved += OnEnemyRemoved;
        _enemySpawner.EnemyDefeated += OnEnemyDefeated;
        _enemySpawner.EnemyContacted += OnEnemyContacted;
        UpdateLivesLabel();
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
            _enemySpawner.EnemyContacted -= OnEnemyContacted;
        }
    }

    public override void _Process(double delta)
    {
        if (_lives <= 0)
        {
            return;
        }

        if (_target?.HasStartedCombo != true)
        {
            SelectTarget(null);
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
        GameKey? firstPressedKey = frame.Pressed.Count == 0 ? null : frame.Pressed[0];
        SelectTarget(firstPressedKey);
        _target?.Feed(frame);
    }

    private void SelectTarget(GameKey? firstPressedKey)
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

            var displacement = enemy.GlobalPosition - _player.GlobalPosition;
            displacement.Y = 0f;
            _candidates.Add(new TargetSelector.Candidate(enemy.Id, displacement.LengthSquared(), enemy.FirstKey));
        }

        var currentTargetId = _target is { IsActive: true } ? _target.Id : (int?)null;
        var targetId = TargetSelector.Select(_candidates, currentTargetId, firstPressedKey, _target?.HasStartedCombo == true);
        var target = targetId is { } id ? FindEnemy(id) : null;
        SetTarget(target);
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        StartPlayerDash(enemy.GlobalPosition);
    }

    private void OnEnemyContacted(EnemyController enemy)
    {
        _lives = Math.Max(0, _lives - 1);
        UpdateLivesLabel();
        _enemySpawner.SetSpawningEnabled(_lives > 0);
    }

    private void OnEnemyRemoved(EnemyController enemy)
    {
        if (_target == enemy)
        {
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

    private void StartPlayerDash(Vector3 enemyPosition)
    {
        _dashTween?.Kill();
        _dashTween = CreateTween();
        _dashTween.TweenProperty(_player, "global_position", enemyPosition, 0.125)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _dashTween.TweenProperty(_player, "global_position", _playerHomePosition, 0.125)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.In);
    }

    private void UpdateLivesLabel() => _livesLabel.Text = $"Lives: {_lives}";
}