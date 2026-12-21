using System;
using System.Collections.Generic;
using Godot;
using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;
using PulseRonin.Inputs;

namespace PulseRonin.Gameplay;

public partial class GameController : Node
{
    private static readonly GameKey[] Keys =
    {
        GameKey.Up,
        GameKey.Down,
        GameKey.Left,
        GameKey.Right,
        GameKey.A,
        GameKey.B,
        GameKey.C,
        GameKey.D
    };

    private static readonly Vector3[] SpawnDirections =
    {
        new(0f, 0f, -1f),
        new(0.70710677f, 0f, -0.70710677f),
        new(1f, 0f, 0f),
        new(0.70710677f, 0f, 0.70710677f),
        new(0f, 0f, 1f),
        new(-0.70710677f, 0f, 0.70710677f),
        new(-1f, 0f, 0f),
        new(-0.70710677f, 0f, -0.70710677f)
    };

    private const int StartingLives = 3;

    private readonly List<EnemyController> _enemies = new();
    private readonly List<TargetSelector.Candidate> _candidates = new();
    private readonly RandomNumberGenerator _random = new();
    private InputBuffer _inputBuffer = null!;
    private Node3D _enemyContainer = null!;
    private Node3D _player = null!;
    private Label _livesLabel = null!;
    private Tween? _dashTween;
    private Vector3 _playerHomePosition;
    private EnemyController? _target;
    private int _nextEnemyId;
    private int _lives = StartingLives;
    private double _spawnElapsed;

    [Export] public PackedScene EnemyScene { get; set; } = null!;
    [Export] public EnemyDefinition GremlinDefinition { get; set; } = null!;
    [Export(PropertyHint.Range, "0.5,10.0,0.1")] public float SpawnIntervalSeconds { get; set; } = 3f;
    [Export(PropertyHint.Range, "2.0,10.0,0.1")] public float ApproachTimeSeconds { get; set; } = 6f;
    [Export(PropertyHint.Range, "8.0,15.0,0.1")] public float SpawnRadius { get; set; } = 14f;

    public int LivesRemaining => _lives;
    public int ActiveEnemyCount => _enemies.Count;

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(EnemyScene);
        ArgumentNullException.ThrowIfNull(GremlinDefinition);
        _inputBuffer = GetNode<InputBuffer>("%InputBuffer");
        _enemyContainer = GetNode<Node3D>("%Enemies");
        _player = GetNode<Node3D>("%Player");
        _livesLabel = GetNode<Label>("%LivesLabel");
        _playerHomePosition = _player.GlobalPosition;
        _random.Randomize();
        _inputBuffer.FrameEmitted += OnInputFrameEmitted;
        UpdateLivesLabel();
    }

    public override void _ExitTree()
    {
        if (_inputBuffer is not null)
        {
            _inputBuffer.FrameEmitted -= OnInputFrameEmitted;
        }
    }

    public override void _Process(double delta)
    {
        if (_lives <= 0)
        {
            return;
        }

        _spawnElapsed += delta;
        if (_spawnElapsed >= SpawnIntervalSeconds)
        {
            _spawnElapsed -= SpawnIntervalSeconds;
            SpawnTestEnemy();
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
        for (var index = 0; index < _enemies.Count; index++)
        {
            var enemy = _enemies[index];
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

    private void SpawnTestEnemy()
    {
        var enemy = EnemyScene.Instantiate<EnemyController>();
        var directionIndex = (int)_random.RandiRange(0, SpawnDirections.Length - 1);
        var spawnPosition = SpawnDirections[directionIndex] * SpawnRadius;
        spawnPosition.Y = _playerHomePosition.Y;
        var combo = CreateRandomTestCombo();
        _enemyContainer.AddChild(enemy);
        enemy.Activate(++_nextEnemyId, GremlinDefinition, combo, spawnPosition, _player, ApproachTimeSeconds);
        enemy.Defeated += OnEnemyDefeated;
        enemy.Contacted += OnEnemyContacted;
        _enemies.Add(enemy);
    }

    private Combo CreateRandomTestCombo()
    {
        var first = Keys[(int)_random.RandiRange(0, Keys.Length - 1)];
        var second = Keys[(int)_random.RandiRange(0, Keys.Length - 1)];
        return new Combo(
            new[] { new ComboPhase(new ComboElement[] { new Tap(first), new Tap(second) }) },
            ComboModifier.None,
            false);
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        StartPlayerDash(enemy.GlobalPosition);
        RemoveEnemy(enemy);
    }

    private void OnEnemyContacted(EnemyController enemy)
    {
        RemoveEnemy(enemy);
        _lives = Math.Max(0, _lives - 1);
        UpdateLivesLabel();
    }

    private void RemoveEnemy(EnemyController enemy)
    {
        _enemies.Remove(enemy);
        if (_target == enemy)
        {
            SetTarget(null);
        }

        enemy.QueueFree();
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
        for (var index = 0; index < _enemies.Count; index++)
        {
            if (_enemies[index].Id == id && _enemies[index].IsActive)
            {
                return _enemies[index];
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