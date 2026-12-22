using Godot;

namespace PulseRonin.Gameplay;

[GlobalClass]
public partial class DifficultyConfig : Resource
{
    [Export] public Godot.Collections.Array<DifficultyTierData> Tiers { get; set; } = new();

    /// <summary>GDD 7: a Warden appears on every Nth tier (5, 10, 15, ...). 0 disables it.</summary>
    [Export(PropertyHint.Range, "0,20,1")] public int WardenEveryTiers { get; set; } = 5;
}