using System.Collections.Generic;
using Godot;

namespace RoninRumble.Fx;

/// <summary>
/// Replaces the imported materials of a character model with toon materials chosen by material name.
/// The names are set by tools/models/build_models.py; the colours follow ART_STYLE section 3.
/// </summary>
public static class ToonMaterials
{
    public const string AttireLeft = "AttireLeft";
    public const string AttireRight = "AttireRight";

    private static readonly StringName TintParameter = new("tint");
    private static readonly StringName BrightnessParameter = new("brightness");
    private static readonly StringName BrushParameter = new("brush");
    private static Texture2D? _brush;
    private static readonly Dictionary<string, Material> Shared = new();
    private static Shader? _toon;
    private static ShaderMaterial? _outline;

    private enum Kind
    {
        Toon,
        Glow,
        Translucent
    }

    private readonly record struct Look(Color Tint, float Brightness, Kind Kind, bool Outlined);

    private static readonly Dictionary<string, Look> Palette = new()
    {
        ["Gi"] = new(new Color("f4f7ff"), 1.45f, Kind.Toon, true),
        ["Hakama"] = new(new Color("3b3550"), 1.2f, Kind.Toon, true),
        ["Scarf"] = new(new Color("1fd1b2"), 1.2f, Kind.Toon, true),
        ["Mask"] = new(new Color("1a1420"), 1f, Kind.Toon, true),
        ["Hilt"] = new(new Color("211920"), 1f, Kind.Toon, true),
        ["EyeGlow"] = new(new Color("b8fff4"), 2.5f, Kind.Glow, false),
        ["Blade"] = new(new Color("7fffe6"), 2.2f, Kind.Glow, true),
        ["Body"] = new(new Color("211920"), 1f, Kind.Toon, true),
        ["Armor"] = new(new Color("3a2b3d"), 1f, Kind.Toon, true),
        ["EyeWhite"] = new(new Color("f4f7ff"), 1.3f, Kind.Toon, false),
        ["Pupil"] = new(new Color("0a0814"), 1f, Kind.Toon, false),
        ["Ghost"] = new(new Color(0.62f, 0.65f, 0.72f, 0.42f), 1f, Kind.Translucent, false),
        ["Robe"] = new(new Color("5a1424"), 1.1f, Kind.Toon, true),
        ["Trim"] = new(new Color("ffc14d"), 1.1f, Kind.Toon, true),
        ["WardenEye"] = new(new Color("ff4d4d"), 2.6f, Kind.Glow, false),
        // People (Step 20): skin tones, hair and street clothes stay muted so the key-coloured attire pops.
        ["Skin"] = new(new Color("e8b08a"), 1.15f, Kind.Toon, true),
        ["SkinTan"] = new(new Color("c08560"), 1.1f, Kind.Toon, true),
        ["SkinDark"] = new(new Color("7d5038"), 1.1f, Kind.Toon, true),
        ["Hair"] = new(new Color("1c1620"), 1f, Kind.Toon, true),
        ["Jeans"] = new(new Color("4a5878"), 1.05f, Kind.Toon, true),
        ["Boots"] = new(new Color("2a2026"), 1f, Kind.Toon, true),
        ["Shirt"] = new(new Color("ece6dc"), 1.2f, Kind.Toon, true),
        ["Track"] = new(new Color("2e3150"), 1.05f, Kind.Toon, true),
        ["Sneaker"] = new(new Color("f2f2f2"), 1.25f, Kind.Toon, true),
        [AttireLeft] = new(Colors.White, 1f, Kind.Toon, true),
        [AttireRight] = new(Colors.White, 1f, Kind.Toon, true)
    };

    /// <summary>
    /// Applies the palette to every mesh under <paramref name="root"/>. Shared materials are reused across
    /// instances; attire materials are created per call so each pooled enemy can tint its own sides.
    /// </summary>
    public static (ShaderMaterial? Left, ShaderMaterial? Right) Apply(Node root)
    {
        ShaderMaterial? left = null;
        ShaderMaterial? right = null;
        foreach (var node in root.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            var mesh = (MeshInstance3D)node;
            for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
            {
                var name = mesh.Mesh.SurfaceGetMaterial(surface)?.ResourceName ?? string.Empty;
                if (!Palette.TryGetValue(name, out var look))
                {
                    GD.PushWarning($"{root.Name}: no palette entry for material '{name}'.");
                    continue;
                }

                Material material;
                if (name == AttireLeft || name == AttireRight)
                {
                    var attire = CreateToon(look);
                    if (name == AttireLeft)
                    {
                        left = attire;
                    }
                    else
                    {
                        right = attire;
                    }

                    material = attire;
                }
                else if (!Shared.TryGetValue(name, out material!))
                {
                    material = look.Kind switch
                    {
                        Kind.Glow => CreateGlow(look),
                        Kind.Translucent => CreateTranslucent(look),
                        _ => CreateToon(look)
                    };
                    Shared[name] = material;
                }

                mesh.SetSurfaceOverrideMaterial(surface, material);
            }
        }

        return (left, right);
    }

    public static void SetTint(ShaderMaterial material, Color tint) => material.SetShaderParameter(TintParameter, tint);

    private static ShaderMaterial CreateToon(Look look)
    {
        _toon ??= GD.Load<Shader>("res://assets/shaders/toon.gdshader");
        var material = new ShaderMaterial { Shader = _toon, NextPass = look.Outlined ? Outline() : null };
        material.SetShaderParameter(TintParameter, look.Tint);
        material.SetShaderParameter(BrightnessParameter, look.Brightness);
        material.SetShaderParameter(BrushParameter, _brush ??= GD.Load<Texture2D>("res://assets/textures/brush.png"));
        return material;
    }

    private static StandardMaterial3D CreateGlow(Look look) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = look.Tint * look.Brightness,
        NextPass = look.Outlined ? Outline() : null
    };

    private static StandardMaterial3D CreateTranslucent(Look look) => new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = look.Tint,
        Roughness = 1f,
        RimEnabled = true,
        Rim = 0.6f
    };

    private static ShaderMaterial Outline() =>
        _outline ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shaders/outline.gdshader") };
}
