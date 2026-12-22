using Godot;

namespace RoninRumble.Gameplay;

[GlobalClass]
public partial class DifficultyConfig : Resource
{
    [Export] public Godot.Collections.Array<DifficultyWaveData> Waves { get; set; } = new();

    /// <summary>GDD 7: a Warden appears on every Nth wave (5, 10, 15, ...). 0 disables it.</summary>
    [Export(PropertyHint.Range, "0,20,1")] public int WardenEveryWaves { get; set; } = 5;
}