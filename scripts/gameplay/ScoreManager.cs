using System;
using Godot;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Gameplay;

/// <summary>GDD 9.1: turns judged strikes into points, and pays the decoy restraint bonus.</summary>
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
        _enemySpawner.DecoyPassed += OnDecoyPassed;
    }

    public override void _ExitTree()
    {
        if (_enemySpawner is not null)
        {
            _enemySpawner.DecoyPassed -= OnDecoyPassed;
        }
    }

    /// <summary>Scores a landed strike against the streak it extends.</summary>
    public void RecordHit(Judgment judgment) =>
        _runState.RecordHit(judgment, ScoreCalculator.HitScore(judgment, _runState.Streak, IsOverdriveActive));

    private void OnDecoyPassed(EnemyController enemy) => _runState?.RecordDecoyPassed();
}