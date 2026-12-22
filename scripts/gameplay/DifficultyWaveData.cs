using Godot;

namespace RoninRumble.Gameplay;

[GlobalClass]
public partial class DifficultyWaveData : Resource
{
    [Export] public int Wave { get; set; } = 1;
    [Export] public float BudgetMin { get; set; } = 1f;
    [Export] public float BudgetMax { get; set; } = 2f;
    [Export] public int MaxOnScreen { get; set; } = 1;
    [Export] public float SpawnInterval { get; set; } = 2.5f;
    [Export] public float ApproachTime { get; set; } = 6f;
    [Export] public Godot.Collections.Array<string> Unlocks { get; set; } = new();
    [Export] public float ModifierChance { get; set; }

    /// <summary>Enemy definition names this wave may spawn (EnemyDefinition.EnemyName).</summary>
    [Export] public Godot.Collections.Array<string> EnemyTypes { get; set; } = new() { "Gremlin" };
}