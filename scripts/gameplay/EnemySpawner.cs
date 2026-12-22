using System;
using System.Collections.Generic;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Gameplay;

public partial class EnemySpawner : Node
{
    private const int PoolSize = 16;
    private const float TeachingSlowdown = 1.5f;
    private const float SplitOffset = 1.1f;
    private const float MinSplitDistance = 2.5f;
    private const float MinSplitApproachFraction = 0.15f;
    private const int MaxActiveEnemies = 8;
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
    private readonly Queue<EnemyDefinition> _typeQueue = new();
    private readonly Dictionary<string, EnemyDefinition> _definitions = new();
    private readonly List<EnemyDefinition> _choices = new();
    private readonly List<float> _weights = new();
    private readonly HashSet<string> _lastTypes = new();
    private DifficultyDirector _difficultyDirector = null!;
    private OverdriveController _overdrive = null!;
    private Node3D _enemyContainer = null!;
    private Node3D _player = null!;
    private ComboGenerator _generator = null!;
    private System.Random _spawnRandom = null!;
    private ComboUnlocks _lastUnlocks;
    private double _spawnElapsed;
    private Vector3? _reservedDirection;
    private int _nextEnemyId;
    private bool _spawningEnabled = true;
    private bool _wardenQueued;
    private readonly AssistTracker _assist = new();
    private RoninRumble.Core.Events _events = null!;
    private bool _assisted;
    private int _lives = RunState.StartingLives;

    [Export] public PackedScene EnemyScene { get; set; } = null!;
    [Export] public EnemyDefinition GremlinDefinition { get; set; } = null!;

    /// <summary>Every enemy type a wave can name in DifficultyWaveData.EnemyTypes.</summary>
    [Export] public Godot.Collections.Array<EnemyDefinition> Definitions { get; set; } = new();

    /// <summary>The mini-boss that arrives on every DifficultyConfig.WardenEveryWaves wave.</summary>
    [Export] public EnemyDefinition? WardenDefinition { get; set; }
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
        _overdrive = GetNode<OverdriveController>("%Overdrive");
        _enemyContainer = GetNode<Node3D>("%Enemies");
        _player = GetNode<Node3D>("%Player");
        // An explicit seed (tests, tools) wins, then the run setup (Daily Seed), then a random one.
        var setup = GetNode<RoninRumble.Core.GameState>("/root/GameState").Setup;
        _assisted = setup.Assisted;
        _events = GetNode<RoninRumble.Core.Events>("/root/Events");
        _events.RunStateChanged += OnRunStateChanged;
        if (Seed == 0)
        {
            Seed = setup.Seed;
        }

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
        _difficultyDirector.WaveChanged += OnWaveChanged;
        foreach (var definition in Definitions)
        {
            _definitions[definition.EnemyName] = definition;
        }

        _definitions.TryAdd(GremlinDefinition.EnemyName, GremlinDefinition);
        if (WardenDefinition is not null)
        {
            _definitions.TryAdd(WardenDefinition.EnemyName, WardenDefinition);
        }
        var allTypes = _difficultyDirector.AllEnemyTypes;
        for (var wave = 0; wave < allTypes.Count; wave++)
        {
            foreach (var name in allTypes[wave])
            {
                if (!_definitions.ContainsKey(name))
                {
                    throw new InvalidOperationException($"Wave {wave + 1} names unknown enemy type '{name}'.");
                }
            }
        }

        foreach (var name in _difficultyDirector.CurrentEnemyTypes)
        {
            _lastTypes.Add(name);
        }

        // Practising a Warden wave should include the Warden.
        _wardenQueued = _difficultyDirector.CurrentWave > 1 && _difficultyDirector.IsWardenWave(_difficultyDirector.CurrentWave);

        for (var index = 0; index < PoolSize; index++)
        {
            var enemy = EnemyScene.Instantiate<EnemyController>();
            _enemyContainer.AddChild(enemy);
            enemy.Defeated += OnEnemyDefeated;
            enemy.Contacted += OnEnemyContacted;
            enemy.SummonRequested += OnSummonRequested;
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
            _difficultyDirector.WaveChanged -= OnWaveChanged;
        }

        if (_events is not null)
        {
            _events.RunStateChanged -= OnRunStateChanged;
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

    private void SpawnEnemy(WaveSettings settings, Vector3 direction)
    {
        var activeFirstKeys = GetActiveFirstKeys(settings.Wave);
        var isWarden = _wardenQueued && WardenDefinition is not null;
        _wardenQueued = false;
        EnemyDefinition? queued = null;
        var isNewType = !isWarden && _typeQueue.TryDequeue(out queued);
        var definition = isWarden ? WardenDefinition! : isNewType ? queued! : PickDefinition();
        var phases = definition.MaxPhases > definition.Phases
            ? _spawnRandom.Next(definition.Phases, definition.MaxPhases + 1)
            : definition.Phases;
        var comboSettings = Boosted(_overdrive.IsActive ? Mastered(settings) : settings, definition.BudgetMultiplier);
        if (_assisted && _assist.NextBudgetReduction() is var easing and > 0)
        {
            comboSettings = Eased(comboSettings, easing, phases);
        }
        // Teaching combos go to real enemies only, so a decoy never swallows the lesson.
        var teachingUnlock = ComboUnlocks.None;
        var isTeaching = !definition.IsDecoy && !definition.IsBoss && !_overdrive.IsActive &&
                         _teachingQueue.TryDequeue(out teachingUnlock);
        var combo = isTeaching
            ? _generator.NextTeaching(teachingUnlock, phases, false, activeFirstKeys)
            : _generator.Next(comboSettings, phases, definition.IsDecoy, activeFirstKeys);
        var approachTime = settings.ApproachTime * (isTeaching || isNewType ? TeachingSlowdown : 1f) *
                           (_assisted ? RunSetup.AssistApproachFactor : 1f);
        Spawn(definition, combo, _player.GlobalPosition + direction * SpawnRadius, approachTime);
    }

    /// <summary>GDD 9.3: Overdrive tags use only mastered types and no modifiers.</summary>
    private static WaveSettings Mastered(WaveSettings settings) => new(
        settings.Wave, settings.BudgetMin, settings.BudgetMax, settings.MaxOnScreen, settings.SpawnInterval,
        settings.ApproachTime, MasteredUnlocks.For(settings.Unlocks), 0f);

    /// <summary>Dynamic assist: one budget point cheaper, never below one input per phase.</summary>
    private static WaveSettings Eased(WaveSettings settings, int reduction, int phases) => new(
        settings.Wave, Math.Max(phases, settings.BudgetMin - reduction), Math.Max(phases, settings.BudgetMax - reduction),
        settings.MaxOnScreen, settings.SpawnInterval, settings.ApproachTime, settings.Unlocks, settings.ModifierChance);

    private void OnRunStateChanged(RunState state)
    {
        if (state.Lives < _lives)
        {
            _assist.RecordLifeLost(Time.GetTicksMsec() / 1000d);
        }

        _lives = state.Lives;
    }

    private static WaveSettings Boosted(WaveSettings settings, float multiplier) => multiplier <= 1f
        ? settings
        : new WaveSettings(settings.Wave, settings.BudgetMin * multiplier, settings.BudgetMax * multiplier,
            settings.MaxOnScreen, settings.SpawnInterval, settings.ApproachTime, settings.Unlocks, settings.ModifierChance);

    private void Spawn(EnemyDefinition definition, Combo combo, Vector3 position, float approachTime)
    {
        var enemy = _pool.Count > 0 ? _pool.Pop() : CreatePooledEnemy();
        enemy.Activate(++_nextEnemyId, definition, combo, position, _player, approachTime);
        _active.Add(enemy);
        EnemySpawned?.Invoke(enemy);
    }

    /// <summary>Tutorial lessons: one Gremlin with a hand-written combo from a chosen edge.</summary>
    public EnemyController SpawnScripted(Combo combo, Vector3 direction, float approachTime)
    {
        Spawn(GremlinDefinition, combo, _player.GlobalPosition + direction.Normalized() * SpawnRadius, approachTime);
        return _active[^1];
    }

    private EnemyDefinition PickDefinition()
    {
        _choices.Clear();
        _weights.Clear();
        foreach (var name in _difficultyDirector.CurrentEnemyTypes)
        {
            _choices.Add(_definitions[name]);
            _weights.Add(_definitions[name].SpawnWeight);
        }

        // A single type needs no draw, which keeps wave 1 runs on the same seed sequence.
        return _choices.Count == 1 ? _choices[0] : _choices[EnemyPicker.Pick(_weights, _spawnRandom.NextDouble())];
    }

    /// <summary>A Splitter bursts into two single-tap Gremlins either side of where it died.</summary>
    private void SpawnSplitlings(Vector3 origin) => SpawnMinions(origin, 2);

    /// <summary>The Warden calls Gremlins in beside itself, never past the eight-enemy screen limit.</summary>
    private void OnSummonRequested(EnemyController summoner)
    {
        if (_spawningEnabled)
        {
            SpawnMinions(summoner.GlobalPosition, Math.Min(summoner.Definition.SummonCount, MaxActiveEnemies - _active.Count));
        }
    }

    /// <summary>Single-tap Gremlins either side of <paramref name="origin"/>, at Gremlin speed.</summary>
    private void SpawnMinions(Vector3 origin, int count)
    {
        var settings = _difficultyDirector.CurrentSettings;
        var toHero = _player.GlobalPosition - origin;
        toHero.Y = 0f;
        var side = new Vector3(-toHero.Z, 0f, toHero.X).Normalized() * SplitOffset;
        for (var index = 0; index < count; index++)
        {
            var sign = index % 2 == 0 ? -1 : 1;
            var offset = origin + side * sign - _player.GlobalPosition;
            offset.Y = 0f;
            var distance = Math.Max(offset.Length(), MinSplitDistance);
            var position = _player.GlobalPosition + offset.Normalized() * distance;
            var combo = _generator.NextTeaching(ComboUnlocks.Tap, 1, false, GetActiveFirstKeys(settings.Wave));
            var approach = settings.ApproachTime * Math.Clamp(distance / SpawnRadius, MinSplitApproachFraction, 1f);
            Spawn(GremlinDefinition, combo, position, approach);
        }
    }

    private HashSet<GameKey>? GetActiveFirstKeys(int wave)
    {
        if (wave >= 8)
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
        enemy.SummonRequested += OnSummonRequested;
        enemy.Deactivate();
        return enemy;
    }

    private void OnWaveChanged(WaveSettings settings)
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
        _wardenQueued |= _difficultyDirector.IsWardenWave(settings.Wave);
        foreach (var name in _difficultyDirector.CurrentEnemyTypes)
        {
            if (_lastTypes.Add(name))
            {
                _typeQueue.Enqueue(_definitions[name]);
            }
        }
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        EnemyDefeated?.Invoke(enemy);
        var origin = enemy.GlobalPosition;
        var splits = enemy.Definition.Splits;
        RemoveEnemy(enemy);
        if (splits && _spawningEnabled)
        {
            SpawnSplitlings(origin);
        }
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