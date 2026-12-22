using Godot;

namespace RoninRumble.Fx;

/// <summary>On the Arena root: paints the street set's models with <see cref="StreetMaterials"/>.</summary>
public partial class ArenaDressing : Node3D
{
    public override void _Ready()
    {
        StreetMaterials.Apply(GetNode("Street"));
        // From the high camera, building shadows would fall across the play area, and the railings' thin bars cost a
        // second pass for little; only the small props cast shadows.
        foreach (var group in new[] { "Street/Skyline", "Street/Railings" })
        {
            foreach (var node in GetNode(group).FindChildren("*", nameof(GeometryInstance3D), true, false))
            {
                ((GeometryInstance3D)node).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
        }
    }
}