using System;
using System.Collections.Generic;
using Godot;
using PulseRonin.Combos;

namespace PulseRonin.Gameplay;

public partial class EnemySpawner : Node
{
    private const int PoolSize = 16;
    public const double WarningSeconds = 0.5;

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

    private readonly Stack<EnemyController> _pool = new();
    private readonly List<EnemyController> _active = new();
    private readonly HashSet<GameKey> _activeFirstKeys = new();
    private readonly Queue<ComboUnlocks> _teachingQueue = new();
    private DifficultyDirector _difficultyDirector = null!;
    private Node3D _enemyContainer = null!;
    private Node3D _player = null!;
    private ComboGenerator _generator = null!;
    private System.Random _spawnRandom = null!;
    private ComboUnlocks _lastUnlocks;
    private double _spawnElapsed;
    private Vector3? _reservedDirection;
    private int _nextEnemyId;
    private bool _spawningEnabled = true;

    [Export] public PackedScene EnemyScene { get; set; } = null!;
    [Export] public EnemyDefinition GremlinDefinition { get; set; } = null!;
    [Export] public long Seed { get; set; }
    [Export(PropertyHint.Range, "8.0,15.0,0.1")] public float SpawnRadius { get; set; } = 14f;

    public event Action<Vector3?>? SpawnWarningChanged;
    public event Action<EnemyController>? EnemySpawned;
    public event Action<EnemyController>? EnemyRemoved;
    public event Action<EnemyController>? EnemyDefeated;
    public event Action<EnemyController>? EnemyContacted;

    public IReadOnlyList<EnemyController> ActiveEnemies => _active;

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(EnemyScene);
        ArgumentNullException.ThrowIfNull(GremlinDefinition);
        _difficultyDirector = GetNode<DifficultyDirector>("%DifficultyDirector");
        _enemyContainer = GetNode<Node3D>("%Enemies");
        _player = GetNode<Node3D>("%Player");
        if (Seed == 0)
        {
            var randomSeed = new RandomNumberGenerator();
            randomSeed.Randomize();
            Seed = unchecked((long)(((ulong)randomSeed.Randi() << 32) | randomSeed.Randi()));
        }

        GD.Print($"Run seed: {Seed}");
        var unsignedSeed = unchecked((ulong)Seed);
        _spawnRandom = new System.Random(unchecked((int)(unsignedSeed ^ (unsignedSeed >> 32))));
        _generator = new ComboGenerator(_spawnRandom, true);
        _lastUnlocks = _difficultyDirector.CurrentSettings.Unlocks;
        _difficultyDirector.TierChanged += OnTierChanged;

        for (var index = 0; index < PoolSize; index++)
        {
            var enemy = EnemyScene.Instantiate<EnemyController>();
            _enemyContainer.AddChild(enemy);
            enemy.Defeated += OnEnemyDefeated;
            enemy.Contacted += OnEnemyContacted;
            enemy.Deactivate();
            _pool.Push(enemy);
        }
    }

    public override void _Process(double delta)
    {
        if (!_spawningEnabled)
        {
            return;
        }

        var settings = _difficultyDirector.CurrentSettings;
        var interval = settings.SpawnInterval;
        if (_active.Count >= settings.MaxOnScreen)
        {
            _spawnElapsed = Math.Min(_spawnElapsed, interval);
            return;
        }

        _spawnElapsed += delta;
        while (_spawnElapsed >= interval - WarningSeconds && _active.Count < settings.MaxOnScreen)
        {
            if (_reservedDirection is null)
            {
                _reservedDirection = SpawnDirections[_spawnRandom.Next(SpawnDirections.Length)];
                SpawnWarningChanged?.Invoke(_reservedDirection);
            }

            if (_spawnElapsed < interval)
            {
                break;
            }

            var direction = _reservedDirection.Value;
            ClearWarning();
            _spawnElapsed -= interval;
            SpawnEnemy(settings, direction);
        }
    }

    public override void _ExitTree()
    {
        if (_difficultyDirector is not null)
        {
            _difficultyDirector.TierChanged -= OnTierChanged;
        }
    }

    public void SetSpawningEnabled(bool enabled)
    {
        _spawningEnabled = enabled;
        if (!enabled)
        {
            ClearWarning();
        }
    }

    private void ClearWarning()
    {
        if (_reservedDirection is not null)
        {
            _reservedDirection = null;
            SpawnWarningChanged?.Invoke(null);
        }
    }

    public void KnockBackActiveEnemies(float distanceFraction)
    {
        for (var index = 0; index < _active.Count; index++)
        {
            _active[index].ApplyKnockback(distanceFraction);
        }
    }

    private void SpawnEnemy(TierSettings settings, Vector3 direction)
    {
        var activeFirstKeys = GetActiveFirstKeys(settings.Tier);
        var isTeaching = _teachingQueue.TryDequeue(out var teachingUnlock);
        var combo = isTeaching
            ? _generator.NextTeaching(teachingUnlock, GremlinDefinition.Phases, GremlinDefinition.IsDecoy, activeFirstKeys)
            : _generator.Next(settings, GremlinDefinition.Phases, GremlinDefinition.IsDecoy, activeFirstKeys);
        var enemy = _pool.Count > 0 ? _pool.Pop() : CreatePooledEnemy();
        var spawnPosition = _player.GlobalPosition + direction * SpawnRadius;
        var approachTime = settings.ApproachTime * (isTeaching ? 1.5f : 1f);
        enemy.Activate(++_nextEnemyId, GremlinDefinition, combo, spawnPosition, _player, approachTime);
        _active.Add(enemy);
        EnemySpawned?.Invoke(enemy);
    }

    private HashSet<GameKey>? GetActiveFirstKeys(int tier)
    {
        if (tier >= 8)
        {
            return null;
        }

        _activeFirstKeys.Clear();
        foreach (var enemy in _active)
        {
            _activeFirstKeys.Add(enemy.FirstKey);
        }

        return _activeFirstKeys;
    }

    private EnemyController CreatePooledEnemy()
    {
        var enemy = EnemyScene.Instantiate<EnemyController>();
        _enemyContainer.AddChild(enemy);
        enemy.Defeated += OnEnemyDefeated;
        enemy.Contacted += OnEnemyContacted;
        enemy.Deactivate();
        return enemy;
    }

    private void OnTierChanged(TierSettings settings)
    {
        var newlyUnlocked = settings.Unlocks & ~_lastUnlocks;
        if ((newlyUnlocked & ComboUnlocks.Chord) != 0)
        {
            _teachingQueue.Enqueue(ComboUnlocks.Chord);
        }
        else if ((newlyUnlocked & ComboUnlocks.Hold) != 0)
        {
            _teachingQueue.Enqueue(ComboUnlocks.Hold);
        }
        else if ((newlyUnlocked & ComboUnlocks.Mash) != 0)
        {
            _teachingQueue.Enqueue(ComboUnlocks.Mash);
        }

        _lastUnlocks = settings.Unlocks;
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        EnemyDefeated?.Invoke(enemy);
        RemoveEnemy(enemy);
    }

    private void OnEnemyContacted(EnemyController enemy)
    {
        EnemyContacted?.Invoke(enemy);
        RemoveEnemy(enemy);
    }

    private void RemoveEnemy(EnemyController enemy)
    {
        if (!_active.Remove(enemy))
        {
            return;
        }

        enemy.Deactivate();
        _pool.Push(enemy);
        EnemyRemoved?.Invoke(enemy);
    }
}