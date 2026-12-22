using System;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Gameplay;

public partial class LivesManager : Node
{
    private const double InvulnerabilitySeconds = 1d;
    private const float ContactKnockbackFraction = 0.15f;

    private EnemySpawner _enemySpawner = null!;
    private DifficultyDirector _difficultyDirector = null!;
    private RunState _runState = null!;
    private double _invulnerableUntil;

    /// <summary>The tutorial never costs lives: a lesson that reaches the hero simply restarts.</summary>
    public bool Enabled { get; set; } = true;

    public override void _Ready()
    {
        _enemySpawner = GetNode<EnemySpawner>("%EnemySpawner");
        _difficultyDirector = GetNode<DifficultyDirector>("%DifficultyDirector");
    }

    public void Initialize(RunState runState)
    {
        ArgumentNullException.ThrowIfNull(runState);
        _runState = runState;
        _enemySpawner.EnemyContacted += OnEnemyContacted;
        _difficultyDirector.WaveChanged += OnWaveChanged;
    }

    public override void _ExitTree()
    {
        if (_enemySpawner is not null)
        {
            _enemySpawner.EnemyContacted -= OnEnemyContacted;
        }

        if (_difficultyDirector is not null)
        {
            _difficultyDirector.WaveChanged -= OnWaveChanged;
        }
    }

    private void OnEnemyContacted(EnemyController enemy)
    {
        // Decoys walk through the hero harmlessly; ScoreManager pays the restraint bonus.
        if (_runState is null || _runState.IsGameOver || enemy.IsDecoy || !Enabled)
        {
            return;
        }

        var now = Time.GetTicksUsec() / 1_000_000d;
        if (now < _invulnerableUntil)
        {
            return;
        }

        _invulnerableUntil = now + InvulnerabilitySeconds;
        _enemySpawner.KnockBackActiveEnemies(ContactKnockbackFraction);
        _runState.LoseLife();
    }

    private void OnWaveChanged(WaveSettings settings)
    {
        while (_runState.WaveReached < settings.Wave)
        {
            _runState.AdvanceWave();
        }
    }
}