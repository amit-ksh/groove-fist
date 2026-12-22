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
    /// <summary>Queued replacements are at least this far apart, so two never walk in on the same frame.</summary>
    private const double StaggerSeconds = 0.3;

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
    private readonly List<double> _respawnAt = new();
    private DifficultyDirector _difficultyDirector = null!;
    private OverdriveController _overdrive = null!;
    private Node3D _enemyContainer = null!;
    private Node3D _player = null!;
    private ComboGenerator _generator = null!;
    private System.Random _spawnRandom = null!;
    private ComboUnlocks _lastUnlocks;
    private double _clock;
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

    /// <summary>Every enemy type a stage can name in DifficultyStageData.EnemyTypes.</summary>
    [Export] public Godot.Collections.Array<EnemyDefinition> Definitions { get; set; } = new();

    /// <summary>The mini-boss that walks in every DifficultyConfig.WardenEverySeconds.</summary>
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
        _difficultyDirector.StageReached += OnStageReached;
        _difficultyDirector.WardenDue += OnWardenDue;
        foreach (var definition in Definitions)
        {
            _definitions[definition.EnemyName] = definition;
        }

        _definitions.TryAdd(GremlinDefinition.EnemyName, GremlinDefinition);
        if (WardenDefinition is not null)
        {
            _definitions.TryAdd(WardenDefinition.EnemyName, WardenDefinition);
        }
        foreach (var types in _difficultyDirector.AllEnemyTypes)
        {
            foreach (var name in types)
            {
                if (!_definitions.ContainsKey(name))
                {
                    throw new InvalidOperationException($"The difficulty curve names unknown enemy type '{name}'.");
                }
            }
        }

        foreach (var name in _difficultyDirector.CurrentEnemyTypes)
        {
            _lastTypes.Add(name);
        }

        for (var index = 0; index < PoolSize; index++)
        {
            var enemy = EnemyScene.Instantiate<EnemyController>();
            _enemyContainer.AddChild(enemy);
            enemy.Defeated += OnEnemyDefeated;
            enemy.Contacted += OnEnemyContacted;
        enemy.AttackFinished += RemoveEnemy;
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

        _clock += delta;
        var settings = _difficultyDirector.CurrentSettings;
        // Kill-driven: every enemy missing from the population gets a replacement, RespawnDelay from now. Killing
        // faster brings the next enemy sooner; the game never makes the player wait on a timer.
        var population = Math.Min(settings.Population, MaxActiveEnemies);
        while (_active.Count + _respawnAt.Count < population)
        {
            Queue(_clock + settings.RespawnDelay);
        }

        while (_respawnAt.Count > 0 && _active.Count < MaxActiveEnemies)
        {
            if (_reservedDirection is null && _respawnAt[0] - _clock <= WarningSeconds)
            {
                _reservedDirection = SpawnDirections[_spawnRandom.Next(SpawnDirections.Length)];
                SpawnWarningChanged?.Invoke(_reservedDirection);
            }

            if (_respawnAt[0] > _clock || _reservedDirection is not { } direction)
            {
                break;
            }

            ClearWarning();
            _respawnAt.RemoveAt(0);
            SpawnEnemy(settings, direction);
        }
    }

    /// <summary>Queues a spawn at <paramref name="at"/> (game time), kept in order and staggered.</summary>
    private void Queue(double at)
    {
        var index = _respawnAt.Count;
        while (index > 0 && _respawnAt[index - 1] > at)
        {
            index--;
        }

        if (index > 0)
        {
            at = Math.Max(at, _respawnAt[index - 1] + StaggerSeconds);
        }

        _respawnAt.Insert(index, at);
        for (var next = index + 1; next < _respawnAt.Count; next++)
        {
            _respawnAt[next] = Math.Max(_respawnAt[next], _respawnAt[next - 1] + StaggerSeconds);
        }
    }

    public override void _ExitTree()
    {
        if (_difficultyDirector is not null)
        {
            _difficultyDirector.StageReached -= OnStageReached;
            _difficultyDirector.WardenDue -= OnWardenDue;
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
            _respawnAt.Clear();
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

    private void SpawnEnemy(DifficultySettings settings, Vector3 direction)
    {
        var activeFirstKeys = GetActiveFirstKeys();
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
    private static DifficultySettings Mastered(DifficultySettings settings) =>
        settings with { Unlocks = MasteredUnlocks.For(settings.Unlocks), ModifierChance = 0f };

    /// <summary>Dynamic assist: one budget point cheaper, never below one input per phase.</summary>
    private static DifficultySettings Eased(DifficultySettings settings, int reduction, int phases) => settings with
    {
        BudgetMin = Math.Max(phases, settings.BudgetMin - reduction), BudgetMax = Math.Max(phases, settings.BudgetMax - reduction)
    };

    private void OnRunStateChanged(RunState state)
    {
        if (state.Lives < _lives)
        {
            _assist.RecordLifeLost(Time.GetTicksMsec() / 1000d);
        }

        _lives = state.Lives;
    }

    private static DifficultySettings Boosted(DifficultySettings settings, float multiplier) => multiplier <= 1f
        ? settings
        : settings with { BudgetMin = settings.BudgetMin * multiplier, BudgetMax = settings.BudgetMax * multiplier };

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

        // A single type needs no draw, which keeps opening runs on the same seed sequence.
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
            var combo = _generator.NextTeaching(ComboUnlocks.Tap, 1, false, GetActiveFirstKeys());
            var approach = settings.ApproachTime * Math.Clamp(distance / SpawnRadius, MinSplitApproachFraction, 1f);
            Spawn(GremlinDefinition, combo, position, approach);
        }
    }

    /// <summary>
    /// Keys that start a phase still to come on the street (every phase, so a Brute or Warden's next phase counts too).
    /// New combos avoid them so a first key always picks exactly one target and no two enemies share a pattern.
    /// </summary>
    private HashSet<GameKey> GetActiveFirstKeys()
    {
        _activeFirstKeys.Clear();
        foreach (var enemy in _active)
        {
            if (enemy.IsActive)
            {
                enemy.AddLeadKeys(_activeFirstKeys);
            }
        }

        return _activeFirstKeys;
    }

    private EnemyController CreatePooledEnemy()
    {
        var enemy = EnemyScene.Instantiate<EnemyController>();
        _enemyContainer.AddChild(enemy);
        enemy.Defeated += OnEnemyDefeated;
        enemy.Contacted += OnEnemyContacted;
        enemy.AttackFinished += RemoveEnemy;
        enemy.SummonRequested += OnSummonRequested;
        enemy.Deactivate();
        return enemy;
    }

    /// <summary>The Warden joins as an extra enemy, on top of the usual population.</summary>
    private void OnWardenDue()
    {
        if (WardenDefinition is null || !_spawningEnabled)
        {
            return;
        }

        _wardenQueued = true;
        Queue(_clock + WarningSeconds);
    }

    private void OnStageReached(int stage)
    {
        var settings = _difficultyDirector.CurrentSettings;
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
        // An attacker stays for its follow-through and leaves on AttackFinished.
        if (!enemy.IsAttacking)
        {
            RemoveEnemy(enemy);
        }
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