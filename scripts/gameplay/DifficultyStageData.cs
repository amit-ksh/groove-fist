using Godot;

namespace RoninRumble.Gameplay;

/// <summary>One stage of the difficulty curve (see DifficultyCurve), as edited in data/difficulty_config.tres.</summary>
[GlobalClass]
public partial class DifficultyStageData : Resource
{
    /// <summary>Run time at which this stage is fully in effect.</summary>
    [Export] public float AtSeconds { get; set; }
    [Export] public float BudgetMin { get; set; } = 1f;
    [Export] public float BudgetMax { get; set; } = 2f;
    [Export] public int Population { get; set; } = 2;
    [Export] public float RespawnDelay { get; set; } = 1f;
    [Export] public float ApproachTime { get; set; } = 6f;
    [Export] public Godot.Collections.Array<string> Unlocks { get; set; } = new();
    [Export] public float ModifierChance { get; set; }

    /// <summary>Enemy definition names this stage may spawn (EnemyDefinition.EnemyName).</summary>
    [Export] public Godot.Collections.Array<string> EnemyTypes { get; set; } = new() { "Gremlin" };
}
