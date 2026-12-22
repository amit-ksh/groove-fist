using System;
using System.Collections.Generic;
using Godot;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Gameplay;

/// <summary>
/// Turns the chart into enemies (GDD 6–7). Bars are written ahead of the beat from the run's seed; each note's enemy
/// sets out from the arena edge exactly its approach beats before it reaches the ring. A note is dropped rather than
/// overfill the screen or double-book a lane. Hits that do not kill send the enemy back to return a few beats later.
/// </summary>
public partial class EnemySpawner : Node
{
    /// <summary>How far past the current beat the chart is always written.</summary>
    public const double LookaheadBeats = 16d;

    public const double WarningSeconds = 0.5;

    /// <summary>A Bruiser or Warden returns this many beats after each hit that does not finish it.</summary>
    public const double ReturnBeats = 2d;

    private const int PoolSize = 16;
    private const double MinApproachBeats = 1.5d;
    private const double MaxApproachBeats = 12d;
    private const double AssistExtraBeats = 2d;
    private const double TeachingExtraBeats = 2d;
    private const double OpeningLeadBeats = 3d;
    private const float SplitDistance = EnemyController.RingRadius + 4.5f;

    private readonly Stack<EnemyController> _pool = new();
    private readonly List<EnemyController> _active = new();
    private readonly List<ChartNote> _written = new();
    private readonly List<Pending> _pending = new();
    private readonly Dictionary<string, EnemyDefinition> _definitions = new();
    private readonly List<EnemyDefinition> _choices = new();
    private readonly List<float> _weights = new();
    private readonly HashSet<string> _seenTypes = new();
    private readonly Queue<EnemyDefinition> _teaching = new();
    private DifficultyDirector _difficultyDirector = null!;
    private RhythmConductor _conductor = null!;
    private Node3D _enemyContainer = null!;
    private Node3D _player = null!;
    private RhythmChart _chart = null!;
    private Random _random = null!;
    private double _chartedUntil;
    private int _nextEnemyId;
    private bool _spawningEnabled = true;
    private bool _wardenQueued;
    private bool _assisted;
    private int? _warnedLane;

    private readonly record struct Pending(double Beat, int Lane, EnemyDefinition Definition, double ApproachBeats);

    [Export] public PackedScene EnemyScene { get; set; } = null!;
    [Export] public EnemyDefinition GremlinDefinition { get; set; } = null!;

    /// <summary>Every enemy type a wave can name in DifficultyWaveData.EnemyTypes.</summary>
    [Export] public Godot.Collections.Array<EnemyDefinition> Definitions { get; set; } = new();

    /// <summary>The mini-boss that arrives on every DifficultyConfig.WardenEveryWaves wave.</summary>
    [Export] public EnemyDefinition? WardenDefinition { get; set; }
    [Export] public long Seed { get; set; }
    [Export(PropertyHint.Range, "6.0,15.0,0.1")] public float SpawnRadius { get; set; } = 11f;

    public event Action<Vector3?>? SpawnWarningChanged;
    public event Action<EnemyController>? EnemySpawned;
    public event Action<EnemyController>? EnemyRemoved;
    public event Action<EnemyController>? EnemyDefeated;
    public event Action<EnemyController>? EnemyContacted;
    public event Action<EnemyController>? EnemyStaggered;
    public event Action<EnemyController>? DecoyPassed;

    public IReadOnlyList<EnemyController> ActiveEnemies => _active;

    /// <summary>The judgement windows' scale for this run (Assist widens them).</summary>
    public double WindowScale => _assisted ? Judge.AssistScale : 1d;

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(EnemyScene);
        ArgumentNullException.ThrowIfNull(GremlinDefinition);
        _difficultyDirector = GetNode<DifficultyDirector>("%DifficultyDirector");
        _conductor = GetNode<RhythmConductor>("%Conductor");
        _enemyContainer = GetNode<Node3D>("%Enemies");
        _player = GetNode<Node3D>("%Player");
        // An explicit seed (tests, tools) wins, then the run setup (Daily Seed), then a random one.
        var setup = GetNode<RoninRumble.Core.GameState>("/root/GameState").Setup;
        _assisted = setup.Assisted;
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
        _random = new Random(unchecked((int)(unsignedSeed ^ (unsignedSeed >> 32))));
        _chart = new RhythmChart(_random);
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
            _seenTypes.Add(name);
        }

        // Practising a Warden wave should include the Warden.
        _wardenQueued = _difficultyDirector.CurrentWave > 1 && _difficultyDirector.IsWardenWave(_difficultyDirector.CurrentWave);
        _difficultyDirector.WaveChanged += OnWaveChanged;
        // The first bar starts after a full approach and a short lead, so the opening enemies walk the whole street.
        var opening = _difficultyDirector.CurrentSettings.ApproachBeats + (_assisted ? AssistExtraBeats : 0d) + OpeningLeadBeats;
        _chartedUntil = Math.Ceiling(opening / RhythmChart.BeatsPerBar) * RhythmChart.BeatsPerBar;

        for (var index = 0; index < PoolSize; index++)
        {
            _pool.Push(CreatePooledEnemy());
        }
    }

    public override void _ExitTree()
    {
        if (_difficultyDirector is not null)
        {
            _difficultyDirector.WaveChanged -= OnWaveChanged;
        }
    }

    public override void _Process(double delta)
    {
        if (!_spawningEnabled)
        {
            return;
        }

        var beat = _conductor.Beat;
        while (_chartedUntil < beat + LookaheadBeats)
        {
            WriteBar(_chartedUntil);
            _chartedUntil += RhythmChart.BeatsPerBar;
        }

        UpdateWarning();
        for (var index = 0; index < _pending.Count;)
        {
            var note = _pending[index];
            if (beat < note.Beat - note.ApproachBeats)
            {
                index++;
                continue;
            }

            _pending.RemoveAt(index);
            TrySpawn(note, beat);
        }
    }

    public void SetSpawningEnabled(bool enabled)
    {
        _spawningEnabled = enabled;
        if (!enabled)
        {
            SetWarning(null);
        }
    }

    /// <summary>The live enemy in <paramref name="lane"/> whose arrival is nearest <paramref name="time"/>, if any.</summary>
    public EnemyController? FindInLane(int lane, double time)
    {
        EnemyController? best = null;
        var bestOffset = double.MaxValue;
        foreach (var enemy in _active)
        {
            if (!enemy.IsActive || enemy.Lane != lane)
            {
                continue;
            }

            var offset = Math.Abs(enemy.OffsetFrom(time));
            if (offset < bestOffset)
            {
                bestOffset = offset;
                best = enemy;
            }
        }

        return best;
    }

    /// <summary>Strikes <paramref name="enemy"/>: the last hit defeats it, earlier ones send it back (a Warden steps two lanes).</summary>
    public void Strike(EnemyController enemy)
    {
        var nextLane = enemy.Definition.IsBoss ? Lanes.Offset(enemy.Lane, _random.Next(2) == 0 ? 2 : -2) : enemy.Lane;
        if (!enemy.Definition.IsBoss)
        {
            _chart.Reserve(nextLane, enemy.ArrivalBeat + ReturnBeats);
        }

        enemy.Hit(ReturnBeats, nextLane);
    }

    /// <summary>Tutorial lessons: one Punk in a chosen lane, arriving on a chosen beat.</summary>
    public EnemyController SpawnScripted(int lane, double arrivalBeat, double approachBeats)
    {
        var distance = DistanceFor(arrivalBeat, approachBeats, _conductor.Beat);
        return Spawn(GremlinDefinition, lane, arrivalBeat, distance, 1);
    }

    private void WriteBar(double barStart)
    {
        var wave = _difficultyDirector.CurrentSettings;
        var approach = Math.Clamp(wave.ApproachBeats + (_assisted ? AssistExtraBeats : 0d), MinApproachBeats, MaxApproachBeats);
        if (_wardenQueued && WardenDefinition is not null)
        {
            _wardenQueued = false;
            AddTeachingBar(barStart, WardenDefinition, approach);
            return;
        }

        if (_teaching.TryDequeue(out var lesson))
        {
            AddTeachingBar(barStart, lesson, approach);
            return;
        }

        _choices.Clear();
        _weights.Clear();
        foreach (var name in _difficultyDirector.CurrentEnemyTypes)
        {
            _choices.Add(_definitions[name]);
            _weights.Add(_definitions[name].SpawnWeight);
        }

        _written.Clear();
        _chart.NextBar(barStart, wave, _weights, _written);
        foreach (var note in _written)
        {
            var definition = _choices[note.Type];
            _pending.Add(new Pending(note.Beat, note.Lane, definition, ApproachFor(definition, approach)));
            if (definition.Phases > 1)
            {
                _chart.Reserve(note.Lane, note.Beat + ReturnBeats);
            }
        }
    }

    /// <summary>A new type arrives alone in its own bar, on the downbeat, from a straight lane, a little slower.</summary>
    private void AddTeachingBar(double barStart, EnemyDefinition definition, double approach)
    {
        var lane = _random.Next(4) * 2;
        _chart.Reserve(lane, barStart + ReturnBeats * 4);
        _pending.Add(new Pending(barStart, lane, definition, ApproachFor(definition, approach + TeachingExtraBeats)));
    }

    private static double ApproachFor(EnemyDefinition definition, double approach) =>
        Math.Clamp(approach / Math.Max(0.1f, definition.SpeedMultiplier), MinApproachBeats, MaxApproachBeats);

    private void TrySpawn(Pending note, double beat)
    {
        if (note.Beat <= beat || _active.Count >= _difficultyDirector.CurrentSettings.MaxOnScreen && !note.Definition.IsBoss)
        {
            return;
        }

        foreach (var enemy in _active)
        {
            if (enemy.IsActive && enemy.Lane == note.Lane && Math.Abs(enemy.ArrivalBeat - note.Beat) < 1d)
            {
                return;
            }
        }

        var hits = note.Definition.MaxPhases > note.Definition.Phases
            ? _random.Next(note.Definition.Phases, note.Definition.MaxPhases + 1)
            : note.Definition.Phases;
        Spawn(note.Definition, note.Lane, note.Beat, DistanceFor(note.Beat, note.ApproachBeats, beat), hits);
    }

    /// <summary>The full street for a full approach; a late-starting note starts proportionally nearer.</summary>
    private float DistanceFor(double arrivalBeat, double approachBeats, double beat)
    {
        var fraction = Math.Clamp((arrivalBeat - beat) / approachBeats, 0.05, 1d);
        return EnemyController.RingRadius + (SpawnRadius - EnemyController.RingRadius) * (float)fraction;
    }

    private EnemyController Spawn(EnemyDefinition definition, int lane, double arrivalBeat, float distance, int hits)
    {
        var enemy = _pool.Count > 0 ? _pool.Pop() : CreatePooledEnemy();
        enemy.Activate(++_nextEnemyId, definition, lane, arrivalBeat, distance, _conductor, _player,
            Judge.LateLimit(WindowScale), hits);
        _active.Add(enemy);
        if (_warnedLane == lane)
        {
            SetWarning(null);
        }

        EnemySpawned?.Invoke(enemy);
        return enemy;
    }

    /// <summary>The edge glows WarningSeconds before the next enemy sets out.</summary>
    private void UpdateWarning()
    {
        var now = _conductor.Now;
        int? lane = null;
        var soonest = double.MaxValue;
        foreach (var note in _pending)
        {
            var departs = _conductor.Clock.TimeOf(note.Beat - note.ApproachBeats);
            if (departs - now <= WarningSeconds && departs < soonest)
            {
                soonest = departs;
                lane = note.Lane;
            }
        }

        if (lane != _warnedLane)
        {
            SetWarning(lane);
        }
    }

    private void SetWarning(int? lane)
    {
        _warnedLane = lane;
        if (lane is { } value)
        {
            var (x, z) = Lanes.Direction(value);
            SpawnWarningChanged?.Invoke(new Vector3(x, 0f, z));
        }
        else
        {
            SpawnWarningChanged?.Invoke(null);
        }
    }

    /// <summary>Twins burst into two Punks that return two beats later in the lanes either side.</summary>
    /// <remarks>Takes the lane and beat by value: the defeated Twins are already back in the pool and may be reused.</remarks>
    private void SpawnSplitlings(int twinsLane, double twinsBeat)
    {
        foreach (var steps in new[] { -1, 1 })
        {
            var lane = Lanes.Offset(twinsLane, steps);
            var arrival = twinsBeat + ReturnBeats;
            if (FindInLane(lane, _conductor.Clock.TimeOf(arrival)) is { } other && Math.Abs(other.ArrivalBeat - arrival) < 1d)
            {
                continue;
            }

            _chart.Reserve(lane, arrival);
            Spawn(GremlinDefinition, lane, arrival, SplitDistance, 1);
        }
    }

    /// <summary>The Warden calls Punks in from two free straight lanes, never past the eight-enemy limit.</summary>
    private void OnSummonRequested(EnemyController summoner)
    {
        if (!_spawningEnabled)
        {
            return;
        }

        var arrival = Math.Ceiling(_conductor.Beat) + Math.Max(4d, _difficultyDirector.CurrentSettings.ApproachBeats);
        for (var count = 0; count < summoner.Definition.SummonCount && _active.Count < 8; count++)
        {
            var lane = _random.Next(4) * 2;
            if (lane == summoner.Lane || FindInLane(lane, _conductor.Clock.TimeOf(arrival)) is { } busy &&
                Math.Abs(busy.ArrivalBeat - arrival) < 1d)
            {
                continue;
            }

            _chart.Reserve(lane, arrival);
            Spawn(GremlinDefinition, lane, arrival, SpawnRadius, 1);
            arrival += 1d;
        }
    }

    private EnemyController CreatePooledEnemy()
    {
        var enemy = EnemyScene.Instantiate<EnemyController>();
        _enemyContainer.AddChild(enemy);
        enemy.Defeated += OnEnemyDefeated;
        enemy.Contacted += OnEnemyContacted;
        enemy.Passed += OnDecoyPassed;
        enemy.Staggered += e => EnemyStaggered?.Invoke(e);
        enemy.SummonRequested += OnSummonRequested;
        enemy.Deactivate();
        return enemy;
    }

    private void OnWaveChanged(RhythmWave wave)
    {
        _wardenQueued |= _difficultyDirector.IsWardenWave(wave.Wave);
        foreach (var name in _difficultyDirector.CurrentEnemyTypes)
        {
            if (_seenTypes.Add(name))
            {
                _teaching.Enqueue(_definitions[name]);
            }
        }
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        EnemyDefeated?.Invoke(enemy);
        var (lane, beat, splits) = (enemy.Lane, enemy.ArrivalBeat, enemy.Definition.Splits);
        RemoveEnemy(enemy);
        if (splits && _spawningEnabled)
        {
            SpawnSplitlings(lane, beat);
        }
    }

    private void OnEnemyContacted(EnemyController enemy)
    {
        EnemyContacted?.Invoke(enemy);
        RemoveEnemy(enemy);
    }

    private void OnDecoyPassed(EnemyController enemy)
    {
        DecoyPassed?.Invoke(enemy);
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
