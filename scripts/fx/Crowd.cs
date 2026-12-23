using System;
using System.Collections.Generic;
using Godot;

namespace GrooveFist.Fx;

/// <summary>
/// The club's regulars (BUILD_PLAN Step 35): dancers round the floor, gamers at the cabinets and a pair at the bar.
/// Every spot is at least <see cref="MinDistance"/> from the hero, outside the enemies' 14 m spawn circle, so the crowd
/// never stands in a fight lane, and tags always draw on top. Their tops are softer party colours, no shadow disc and
/// no tag, so no one reads as an enemy, whose attire carries the pure key colours.
/// </summary>
public partial class Crowd : Node3D
{
    public const float MinDistance = 15.5f;

    /// <summary>How many clubbers the club holds; every spot spawns one.</summary>
    public static int Capacity => Spots.Length;
    private const double Beat = 60.0 / 140.0;

    private static readonly string[] Models =
    {
        "res://assets/models/dancera.glb", "res://assets/models/dancerb.glb", "res://assets/models/dancerc.glb"
    };

    private static readonly string[] Clips = { "Bounce", "Arms", "Sway", "Point", "Play" };

    // Rich party colours, a notch darker and less saturated than the enemies' pure key colours, so a clubber reads
    // as a person dressed up, never as a target.
    private static readonly Color[] Tops =
    {
        new(0.92f, 0.9f, 0.88f), new(0.62f, 0.2f, 0.32f), new(0.16f, 0.52f, 0.54f), new(0.8f, 0.62f, 0.24f),
        new(0.58f, 0.44f, 0.8f), new(0.26f, 0.38f, 0.66f), new(0.86f, 0.44f, 0.38f), new(0.2f, 0.18f, 0.24f)
    };

    /// <summary>A spot: where, which model, which clip; facing is toward the floor unless <c>Face</c> is set.</summary>
    private readonly record struct Spot(float X, float Z, int Model, string Clip, float? Face = null);

    private static readonly Spot[] Spots =
    {
        // Gamers at the arcade row, facing their cabinets (east wall, x = 18.2, one every 2 m).
        new(17.3f, -9f, 2, "Play", 90f), new(17.3f, -5f, 1, "Play", 90f), new(17.3f, 7f, 0, "Play", 90f),
        new(17.3f, 11f, 1, "Play", 90f), new(17.3f, -3f, 0, "Play", 90f),
        // Watching over a gamer's shoulder, and a pair either side of the ARCADE sign.
        new(16.1f, -7.6f, 0, "Bounce"), new(16.2f, 9.2f, 2, "Sway"),
        new(16.8f, -1.8f, 0, "Arms"), new(16.8f, 2.1f, 1, "Point"),
        // At the bar (counter x = -16.8), turned toward the floor between the stools.
        new(-15.8f, 0f, 2, "Sway"), new(-15.9f, -5.4f, 1, "Bounce"), new(-15.2f, 5.7f, 0, "Bounce"),
        // West wall, between the lounge booths and the bar.
        new(-16f, -7.2f, 0, "Arms"), new(-15.9f, 7.4f, 2, "Point"), new(-15.4f, 9.6f, 1, "Sway"),
        // North, either side of the DJ stage.
        new(-13.5f, -13.6f, 1, "Bounce"), new(-10.5f, -14.8f, 0, "Sway"), new(-8.2f, -15.8f, 2, "Arms"),
        new(-6.4f, -14.6f, 1, "Point"),
        new(13.5f, -13.6f, 2, "Arms"), new(10.5f, -14.8f, 1, "Bounce"), new(8.2f, -15.8f, 0, "Point"),
        new(6.4f, -14.6f, 2, "Sway"),
        // South, along the camera edge: the middle stays empty because the spawn circle reaches the screen there.
        new(-10.4f, 13.2f, 0, "Bounce"), new(-6.8f, 14.2f, 2, "Sway"), new(8.4f, 13.6f, 1, "Arms"),
        new(12.6f, 13f, 2, "Point")
    };

    private readonly Dictionary<Material, Material> _plain = new();

    // The crowd animates in groups on alternate frames: posing twenty-odd skeletons every frame cost about 4 FPS on
    // integrated graphics, and at this distance a dancer posed every other frame looks the same.
    private const int Groups = 2;
    private readonly List<AnimationPlayer>[] _groups = { new(), new() };
    private readonly double[] _owed = new double[Groups];
    private int _frame;

    /// <summary>A copy of a shared material without its outline pass, made once per material.</summary>
    private Material? WithoutOutline(Material? material)
    {
        if (material is null || material.NextPass is null)
        {
            return material;
        }

        if (!_plain.TryGetValue(material, out var plain))
        {
            plain = (Material)material.Duplicate();
            plain.NextPass = null;
            _plain[material] = plain;
        }

        return plain;
    }

    public override void _Ready()
    {
        // Seeded, so the club looks the same every visit and in every capture.
        var random = new Random(3501);
        var scenes = Array.ConvertAll(Models, path => GD.Load<PackedScene>(path));
        for (var index = 0; index < Spots.Length; index++)
        {
            var spot = Spots[index];
            if (new Vector2(spot.X, spot.Z).Length() < MinDistance)
            {
                GD.PushError($"Crowd spot {index} at ({spot.X}, {spot.Z}) is inside the fight area.");
                continue;
            }

            var person = scenes[spot.Model].Instantiate<Node3D>();
            person.Name = $"Clubber{index}";
            AddChild(person);
            person.Position = new Vector3(spot.X, 0f, spot.Z);
            // Models face +Z; turn each toward the floor centre unless the spot says otherwise.
            person.RotationDegrees = new Vector3(0f, spot.Face ?? Mathf.RadToDeg(Mathf.Atan2(-spot.X, -spot.Z)), 0f);
            var (left, right) = ToonMaterials.Apply(person);
            var top = Tops[random.Next(Tops.Length)];
            foreach (var attire in new[] { left, right })
            {
                if (attire is not null)
                {
                    ToonMaterials.SetTint(attire, top);
                }
            }

            // Shadow and outline passes would triple the crowd's draw calls; at this distance neither reads, and the
            // floor lights still pick them out. The shared toon materials keep their outlines for the fighters.
            foreach (var node in person.FindChildren("*", nameof(MeshInstance3D), true, false))
            {
                var mesh = (MeshInstance3D)node;
                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
                {
                    mesh.SetSurfaceOverrideMaterial(surface, WithoutOutline(mesh.GetSurfaceOverrideMaterial(surface)));
                }
            }

            var animation = person.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            if (animation is null || !animation.HasAnimation(spot.Clip))
            {
                GD.PushError($"{person.Name}: no '{spot.Clip}' clip.");
                continue;
            }

            foreach (var clip in Clips)
            {
                if (animation.HasAnimation(clip))
                {
                    animation.GetAnimation(clip).LoopMode = Animation.LoopModeEnum.Linear;
                }
            }

            animation.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            _groups[index % Groups].Add(animation);
            animation.Play(spot.Clip);
            // Start on a random whole beat, so the crowd moves together on the beat but not in lockstep.
            var length = animation.GetAnimation(spot.Clip).Length;
            animation.Seek(Math.Floor(random.NextDouble() * length / Beat) * Beat % length, true);
        }
    }

    public override void _Process(double delta)
    {
        for (var group = 0; group < Groups; group++)
        {
            _owed[group] += delta;
        }

        var due = _frame++ % Groups;
        foreach (var animation in _groups[due])
        {
            animation.Advance(_owed[due]);
        }

        _owed[due] = 0;
    }
}
