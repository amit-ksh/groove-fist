using Godot;

namespace RoninRumble.Gameplay;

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

    /// <summary>Relative chance among the types a wave allows.</summary>
    [Export(PropertyHint.Range, "0,10,0.1")] public float SpawnWeight { get; set; } = 1f;

    /// <summary>Dasher: stop this fraction of the way in, wait, then dash the rest at the dash multiplier.</summary>
    [Export(PropertyHint.Range, "0,0.95,0.05")] public float PauseAtFraction { get; set; }

    [Export(PropertyHint.Range, "0,3,0.05")] public float PauseSeconds { get; set; }
    [Export(PropertyHint.Range, "1,5,0.1")] public float DashMultiplier { get; set; } = 1f;

    /// <summary>When above Phases, each spawn rolls its phase count in [Phases, MaxPhases].</summary>
    [Export(PropertyHint.Range, "0,4,1")] public int MaxPhases { get; set; }

    /// <summary>Scales the wave's combo budget, so multi-phase bosses still get several glyphs per phase.</summary>
    [Export(PropertyHint.Range, "1,3,0.1")] public float BudgetMultiplier { get; set; } = 1f;

    /// <summary>Seconds between summons while alive (0 = never); each summon brings SummonCount Gremlins.</summary>
    [Export(PropertyHint.Range, "0,20,0.5")] public float SummonInterval { get; set; }

    [Export(PropertyHint.Range, "0,4,1")] public int SummonCount { get; set; } = 2;

    /// <summary>Visual size relative to the standard enemy scale; gameplay distances are unaffected.</summary>
    [Export(PropertyHint.Range, "0.5,2,0.05")] public float ModelScale { get; set; } = 1f;

    /// <summary>Bosses get the full-circle finisher on death.</summary>
    [Export] public bool IsBoss { get; set; }
}
