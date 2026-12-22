using System.Collections.Generic;
using Godot;

namespace RoninRumble.Fx;

/// <summary>
/// Paints the street set (tools/models/build_environment.py) by material name: hand-painted textures mapped in world
/// space (triplanar), so the models need no UVs and every surface shares the floor's texel density. Brass and iron get
/// metal values; window panes and crystals glow. Materials are created once and shared.
/// </summary>
public static class StreetMaterials
{
    private static readonly Dictionary<string, Material> Shared = new();

    private static readonly Dictionary<string, (string Texture, float MetresPerTile)> Painted = new()
    {
        ["Stone"] = ("res://assets/textures/wall_stone.png", 4f),
        ["Brick"] = ("res://assets/textures/wall_brick.png", 4f),
        ["Plaster"] = ("res://assets/textures/wall_plaster.png", 4f),
        ["Roof"] = ("res://assets/textures/roof.png", 2f),
        ["RoofSlate"] = ("res://assets/textures/roof_slate.png", 2f),
        ["RoofClay"] = ("res://assets/textures/roof_clay.png", 2f),
        ["Wood"] = ("res://assets/textures/wood.png", 2f),
        ["Cloth"] = ("res://assets/textures/cloth_red.png", 2f),
        ["ClothAlt"] = ("res://assets/textures/cloth_teal.png", 2f),
        ["Leaves"] = ("res://assets/textures/leaves.png", 1.5f),
    };

    /// <summary>Replaces the imported materials on every mesh under <paramref name="root"/>.</summary>
    public static void Apply(Node root)
    {
        foreach (var node in root.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            var mesh = (MeshInstance3D)node;
            for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
            {
                var name = mesh.Mesh.SurfaceGetMaterial(surface)?.ResourceName ?? string.Empty;
                if (name.Length == 0)
                {
                    continue; // Meshes built in the scene (the kerbs) bring their own material.
                }

                if (Get(name) is { } material)
                {
                    mesh.SetSurfaceOverrideMaterial(surface, material);
                }
                else
                {
                    GD.PushWarning($"{root.Name}: no street material for '{name}'.");
                }
            }
        }
    }

    private static Material? Get(string name)
    {
        if (Shared.TryGetValue(name, out var cached))
        {
            return cached;
        }

        StandardMaterial3D? material = null;
        if (Painted.TryGetValue(name, out var painted))
        {
            material = new StandardMaterial3D
            {
                AlbedoTexture = GD.Load<Texture2D>(painted.Texture),
                // Roofs are mostly what the high camera sees of a building: keep the patina deep, not bright.
                AlbedoColor = name.StartsWith("Roof", System.StringComparison.Ordinal) ? new Color(0.78f, 0.8f, 0.8f) : Colors.White,
                Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1TriplanarSharpness = 4f,
                Uv1Scale = Vector3.One / painted.MetresPerTile,
                Roughness = 0.95f
            };
        }
        else
        {
            material = name switch
            {
                "Brass" => new StandardMaterial3D { AlbedoColor = new Color("c9964c"), Metallic = 0.85f, Roughness = 0.38f },
                "Iron" => new StandardMaterial3D { AlbedoColor = new Color("2c2b33"), Metallic = 0.6f, Roughness = 0.55f },
                "Dark" => new StandardMaterial3D { AlbedoColor = new Color("16131a"), Roughness = 0.9f },
                "Glow" => Glowing(new Color("ffc978"), 0.9f),
                "GlowTeal" => Glowing(new Color("72f2e0"), 0.8f),
                _ => null
            };
        }

        if (material is not null)
        {
            Shared[name] = material;
        }

        return material;
    }

    private static StandardMaterial3D Glowing(Color colour, float energy) => new()
    {
        AlbedoColor = colour,
        EmissionEnabled = true,
        Emission = colour,
        EmissionEnergyMultiplier = energy,
        Roughness = 0.4f
    };
}
