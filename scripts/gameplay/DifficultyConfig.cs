using Godot;

namespace PulseRonin.Gameplay;

[GlobalClass]
public partial class DifficultyConfig : Resource
{
    [Export] public Godot.Collections.Array<DifficultyTierData> Tiers { get; set; } = new();
}