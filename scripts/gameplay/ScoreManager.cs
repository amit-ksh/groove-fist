using System;
using Godot;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Gameplay;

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
    }

    public override void _ExitTree()
    {
        if (_enemySpawner is not null)
        {
            _enemySpawner.EnemyDefeated -= OnEnemyDefeated;
        }
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        if (_runState is null)
        {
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
}