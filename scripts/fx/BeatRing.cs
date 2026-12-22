using System;
using Godot;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Fx;

/// <summary>
/// Drives the hero's ring shader (GDD 5): a flash that decays through each beat, and each lane lit in its key colours
/// by how close its next enemy's arrival is, over the last <see cref="WarnBeats"/> beats.
/// </summary>
public partial class BeatRing : Node
{
    public const double WarnBeats = 2d;

    private static readonly StringName PulseParameter = new("pulse");
    private static readonly StringName LanesParameter = new("lanes");
    private readonly Color[] _laneGlow = new Color[Lanes.Count];
    private readonly Color[] _laneColour = new Color[Lanes.Count];
    private RhythmConductor _conductor = null!;
    private EnemySpawner _spawner = null!;
    private ShaderMaterial _material = null!;

    /// <summary>Current glow per lane (0 to 1), for tests and tools.</summary>
    public float GlowOf(int lane) => _laneGlow[Lanes.Wrap(lane)].A;

    public override void _Ready()
    {
        _conductor = GetNode<RhythmConductor>("%Conductor");
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        var ring = GetNode<MeshInstance3D>("%Player/TargetRing");
        _material = (ShaderMaterial)ring.GetSurfaceOverrideMaterial(0).Duplicate();
        ring.SetSurfaceOverrideMaterial(0, _material);
        for (var lane = 0; lane < Lanes.Count; lane++)
        {
            var keys = Lanes.Keys(lane);
            var first = KeyPalette.Get(keys[0]);
            var last = KeyPalette.Get(keys[^1]);
            _laneColour[lane] = new Color((first.Red + last.Red) / 2f, (first.Green + last.Green) / 2f, (first.Blue + last.Blue) / 2f);
        }
    }

    public override void _Process(double delta)
    {
        var beat = _conductor.Beat;
        var sinceBeat = beat - Math.Floor(beat);
        _material.SetShaderParameter(PulseParameter, (float)Math.Pow(1d - sinceBeat, 3d));
        for (var lane = 0; lane < Lanes.Count; lane++)
        {
            _laneGlow[lane] = _laneColour[lane] with { A = 0f };
        }

        foreach (var enemy in _spawner.ActiveEnemies)
        {
            if (!enemy.IsActive || enemy.IsDecoy)
            {
                continue;
            }

            var beatsAway = enemy.ArrivalBeat - beat;
            if (beatsAway is < -0.25 or > WarnBeats)
            {
                continue;
            }

            var glow = (float)Math.Clamp(1d - Math.Max(0d, beatsAway) / WarnBeats, 0d, 1d);
            if (glow > _laneGlow[enemy.Lane].A)
            {
                _laneGlow[enemy.Lane] = _laneColour[enemy.Lane] with { A = glow };
            }
        }

        _material.SetShaderParameter(LanesParameter, _laneGlow);
    }
}
