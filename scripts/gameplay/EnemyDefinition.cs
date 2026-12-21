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
}