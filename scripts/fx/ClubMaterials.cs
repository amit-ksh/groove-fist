using System.Collections.Generic;
using Godot;

namespace RoninRumble.Fx;

/// <summary>
/// Paints the disco club set (tools/models/build_club.py) by material name: dark lacquered walls, chrome, vinyl,
/// glowing neon and bottles, mirror facets and animated arcade screens. Materials are created once and shared.
/// </summary>
public static class ClubMaterials
{
    private static readonly Dictionary<string, Material> Shared = new();

    /// <summary>Neon tube colours: bright enough to read without bloom, and to bloom where glow is on.</summary>
    private static readonly Dictionary<string, Color> Neon = new()
    {
        ["NeonPink"] = new Color("ff3fb4"),
        ["NeonCyan"] = new Color("3ff2ff"),
        ["NeonYellow"] = new Color("ffd93f"),
        ["NeonPurple"] = new Color("a64dff"),
        ["BottleGreen"] = new Color("3fd97a"),
        ["BottleAmber"] = new Color("ff9a3f"),
        ["BottleBlue"] = new Color("4f7dff"),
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
                    continue; // Meshes built in the scene bring their own material.
                }

                if (Get(name) is { } material)
                {
                    mesh.SetSurfaceOverrideMaterial(surface, material);
                }
                else
                {
                    GD.PushWarning($"{root.Name}: no club material for '{name}'.");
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

        Material? material = Neon.TryGetValue(name, out var neon)
            ? Glowing(neon, name.StartsWith("Bottle", System.StringComparison.Ordinal) ? 1.1f : 2.4f)
            : name switch
            {
                "Wall" => new StandardMaterial3D { AlbedoColor = new Color("140d1f"), Roughness = 0.85f },
                "Panel" => new StandardMaterial3D { AlbedoColor = new Color("2a1840"), Metallic = 0.25f, Roughness = 0.4f },
                "Dark" => new StandardMaterial3D { AlbedoColor = new Color("0b0812"), Roughness = 0.7f },
                "Chrome" => new StandardMaterial3D { AlbedoColor = new Color("d6d9e6"), Metallic = 0.9f, Roughness = 0.22f },
                "Vinyl" => new StandardMaterial3D { AlbedoColor = new Color("c21850"), Roughness = 0.32f, Rim = 0.4f, RimEnabled = true },
                "VinylAlt" => new StandardMaterial3D { AlbedoColor = new Color("1f4fc2"), Roughness = 0.32f, Rim = 0.4f, RimEnabled = true },
                "Wood" => new StandardMaterial3D
                {
                    AlbedoTexture = GD.Load<Texture2D>("res://assets/textures/wood.png"),
                    AlbedoColor = new Color(0.8f, 0.62f, 0.55f),
                    Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / 2f, Roughness = 0.45f
                },
                // Mirror facets: near-perfect metal with a faint glow, so each facet flashes under the spotlights.
                "Mirror" => new StandardMaterial3D
                {
                    AlbedoColor = new Color("e8ecff"), Metallic = 1f, Roughness = 0.06f,
                    EmissionEnabled = true, Emission = new Color("8f9cff"), EmissionEnergyMultiplier = 0.25f
                },
                "Screen" => new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shaders/arcade_screen.gdshader") },
                _ => null
            };

        if (material is not null)
        {
            Shared[name] = material;
        }

        return material;
    }

    private static StandardMaterial3D Glowing(Color colour, float energy) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = colour,
        EmissionEnabled = true,
        Emission = colour,
        EmissionEnergyMultiplier = energy
    };
}
