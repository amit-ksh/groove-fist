using System;
using Godot;

namespace GrooveFist.Tests;

/// <summary>Shared by the benchmark and capture tools to price or preview rendering features.</summary>
public static class RenderFeatures
{
    /// <summary>Profiling aid: "off=ssao,glow,..." switches features off to price each one; "scale=0.75" sets the FSR 3D render scale.</summary>
    public static void DisableFromArgs(Node game)
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            if (argument.StartsWith("scale=", StringComparison.Ordinal))
            {
                var viewport = game.GetViewport();
                viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr;
                viewport.Scaling3DScale = float.Parse(argument[6..], System.Globalization.CultureInfo.InvariantCulture);
                continue;
            }

            if (argument.StartsWith("glowmax=", StringComparison.Ordinal))
            {
                // Keep the scene's enabled glow levels up to the given level only.
                var max = int.Parse(argument[8..]);
                var glow = ((WorldEnvironment)game.FindChildren("*", nameof(WorldEnvironment), true, false)[0]).Environment;
                for (var level = max; level < 7; level++)
                {
                    glow.SetGlowLevel(level, 0f);
                }

                glow.SetGlowLevel(max - 1, 1f);
                continue;
            }

            if (argument.StartsWith("shadowsize=", StringComparison.Ordinal))
            {
                RenderingServer.DirectionalShadowAtlasSetSize(int.Parse(argument[11..]), true);
                continue;
            }

            if (!argument.StartsWith("off=", StringComparison.Ordinal))
            {
                continue;
            }

            var environment = ((WorldEnvironment)game.FindChildren("*", nameof(WorldEnvironment), true, false)[0]).Environment;
            foreach (var feature in argument[4..].Split(','))
            {
                switch (feature)
                {
                    case "ssao": environment.SsaoEnabled = false; break;
                    case "glow": environment.GlowEnabled = false; break;
                    case "fog": environment.FogEnabled = false; break;
                    case "msaa": game.GetViewport().Msaa3D = Viewport.Msaa.Disabled; break;
                    case "shadows":
                        foreach (var light in game.FindChildren("*", nameof(DirectionalLight3D), true, false))
                        {
                            ((Light3D)light).ShadowEnabled = false;
                        }

                        break;
                    case "crowd":
                        game.GetNode<Node3D>("Arena/Club/Crowd").QueueFree();
                        break;
                    case "walls":
                        game.GetNode<Node3D>("Arena/Club/Walls").Visible = false;
                        break;
                    case "labels":
                        foreach (var label in game.FindChildren("*", nameof(Label3D), true, false))
                        {
                            ((Label3D)label).Transparency = 1f;
                        }

                        break;
                    case "floor":
                        game.GetNode<MeshInstance3D>("Arena/Floor").MaterialOverride = new StandardMaterial3D();
                        break;
                    case "outline":
                        foreach (var node in game.FindChildren("*", nameof(MeshInstance3D), true, false))
                        {
                            var mesh = (MeshInstance3D)node;
                            for (var i = 0; i < mesh.GetSurfaceOverrideMaterialCount(); i++)
                            {
                                if (mesh.GetActiveMaterial(i) is { NextPass: not null } material)
                                {
                                    material.NextPass = null;
                                }
                            }
                        }

                        break;
                    case "omni":
                        foreach (var light in game.FindChildren("*", nameof(OmniLight3D), true, false))
                        {
                            ((Light3D)light).Visible = false;
                        }

                        break;
                }
            }
        }
    }

}
