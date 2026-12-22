using System;
using System.Linq;
using Godot;

namespace RoninRumble.Fx;

/// <summary>
/// On the Arena root: paints the disco club's models with <see cref="ClubMaterials"/> and runs its light show. Coloured
/// spotlights sweep the dance floor on slow Lissajous paths and the mirror ball turns (its flecks of light are drawn by
/// the floor shader, disco_floor.gdshader).
/// </summary>
public partial class ArenaDressing : Node3D
{
    private const float SweepReach = 9f;
    private const float BallTurnRate = 0.35f;

    private SpotLight3D[] _spots = Array.Empty<SpotLight3D>();
    private Node3D _ball = null!;
    private double _time;

    public override void _Ready()
    {
        var club = GetNode("Club");
        ClubMaterials.Apply(club);
        // From the high camera, wall shadows would fall across the play area; only the small props cast shadows.
        foreach (var node in GetNode("Club/Walls").FindChildren("*", nameof(GeometryInstance3D), true, false))
        {
            ((GeometryInstance3D)node).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }

        _spots = GetNode("Club/Lights/Sweeps").GetChildren().Cast<SpotLight3D>().ToArray();
        _ball = GetNode<Node3D>("Club/MirrorBall");
    }

    public override void _Process(double delta)
    {
        _time += delta;
        for (var index = 0; index < _spots.Length; index++)
        {
            // Each spot traces its own figure over the floor; different rates keep them from ever syncing up.
            var t = (float)_time * (0.31f + 0.07f * index) + index * 1.7f;
            var aim = new Vector3(Mathf.Sin(t * 1.3f) * SweepReach, 0f, Mathf.Sin(t * 0.9f + index) * SweepReach);
            _spots[index].LookAt(aim, Vector3.Up);
        }

        _ball.RotateY((float)delta * BallTurnRate);
    }
}
