using Godot;

namespace RoninRumble.Gameplay;

[GlobalClass]
public partial class DifficultyConfig : Resource
{
    [Export] public Godot.Collections.Array<DifficultyStageData> Stages { get; set; } = new();

    /// <summary>GDD 7: the Warden walks in every this many seconds of run time. 0 disables it.</summary>
    [Export(PropertyHint.Range, "0,900,1")] public float WardenEverySeconds { get; set; } = 180f;
}
