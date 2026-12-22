using System;
using Godot;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Gameplay;

public partial class ScoreManager : Node
{
    private EnemySpawner _enemySpawner = null!;
    private RunState _runState = null!;

    public bool IsOverdriveActive { get; set; }

    public override void _Ready() => _enemySpawner = GetNode<EnemySpawner>("%EnemySpawner");

    public void Initialize(RunState runState)
    {
        ArgumentNullException.ThrowIfNull(runState);
        _runState = runState;
        _enemySpawner.EnemyDefeated += OnEnemyDefeated;
        _enemySpawner.EnemyContacted += OnEnemyContacted;
    }

    public override void _ExitTree()
    {
        if (_enemySpawner is not null)
        {
            _enemySpawner.EnemyDefeated -= OnEnemyDefeated;
            _enemySpawner.EnemyContacted -= OnEnemyContacted;
        }
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        if (_runState is null)
        {
            return;
        }

        if (enemy.IsDecoy)
        {
            _runState.RecordDecoyStruck();
            return;
        }

        var points = ScoreCalculator.CalculateKillScore(
            enemy.Combo.GlyphCount,
            _runState.CleanKills,
            enemy.ElapsedApproachSeconds,
            enemy.EffectiveApproachTimeSeconds,
            IsOverdriveActive);
        _runState.RecordKill(points);
    }

    private void OnEnemyContacted(EnemyController enemy)
    {
        if (enemy.IsDecoy)
        {
            _runState?.RecordDecoyPassed();
        }
    }
}