using Godot;

namespace RoninRumble.Gameplay;

/// <summary>One row of GDD 8.1, edited in data/difficulty_config.tres.</summary>
[GlobalClass]
public partial class DifficultyWaveData : Resource
{
    [Export] public int Wave { get; set; } = 1;
    [Export(PropertyHint.Range, "60,200,1")] public float Bpm { get; set; } = 128f;

    /// <summary>Beats an enemy walks from the arena edge to the ring (divided by its type's speed).</summary>
    [Export(PropertyHint.Range, "2,12,0.25")] public float ApproachBeats { get; set; } = 8f;

    [Export(PropertyHint.Range, "0,8,0.25")] public float NotesPerBar { get; set; } = 1.5f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float OffbeatChance { get; set; }
    [Export(PropertyHint.Range, "0,1,0.05")] public float DoubleChance { get; set; }
    [Export(PropertyHint.Range, "0,1,0.05")] public float DiagonalChance { get; set; }
    [Export(PropertyHint.Range, "1,8,1")] public int MaxOnScreen { get; set; } = 2;

    /// <summary>Enemy definition names this wave may spawn (EnemyDefinition.EnemyName).</summary>
    [Export] public Godot.Collections.Array<string> EnemyTypes { get; set; } = new() { "Gremlin" };
}
