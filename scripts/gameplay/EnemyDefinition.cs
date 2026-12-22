using Godot;

namespace PulseRonin.Gameplay;

[GlobalClass]
public partial class EnemyDefinition : Resource
{
    [Export] public string EnemyName { get; set; } = "Gremlin";
    [Export] public PackedScene? Model { get; set; }
    [Export(PropertyHint.Range, "0.1,3.0,0.05")] public float SpeedMultiplier { get; set; } = 1f;
    [Export(PropertyHint.Range, "1,4,1")] public int Phases { get; set; } = 1;
    [Export] public bool IsDecoy { get; set; }
    [Export] public bool Splits { get; set; }
    [Export] public int ScoreValue { get; set; } = 100;

    /// <summary>Relative chance among the types a tier allows.</summary>
    [Export(PropertyHint.Range, "0,10,0.1")] public float SpawnWeight { get; set; } = 1f;

    /// <summary>Dasher: stop this fraction of the way in, wait, then dash the rest at the dash multiplier.</summary>
    [Export(PropertyHint.Range, "0,0.95,0.05")] public float PauseAtFraction { get; set; }

    [Export(PropertyHint.Range, "0,3,0.05")] public float PauseSeconds { get; set; }
    [Export(PropertyHint.Range, "1,5,0.1")] public float DashMultiplier { get; set; } = 1f;
}
