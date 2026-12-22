using System;
using System.Threading.Tasks;
using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;

namespace RoninRumble.Tests;

/// <summary>
/// Windowed benchmark for BUILD_PLAN Step 11 ("stays at 60 FPS with 8 enemies"). Not part of the headless suite:
/// run it with a real renderer, e.g. Godot --path . tests/Godot/benchmark/EightEnemyBenchmark.tscn -- 1920x1080
/// </summary>
public partial class EightEnemyBenchmark : Node
{
    private const int Enemies = 8;
    // Long enough for the render scaler to settle (one step per slow second).
    private const double WarmupSeconds = 6d;
    private const double SampleSeconds = 6d;

    public override async void _Ready()
    {
        try
        {
            var size = ParseSize();
            DisplayServer.WindowSetSize(size);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
            var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
            var director = game.GetNode<DifficultyDirector>("DifficultyDirector");
            director.Config = BenchmarkConfig();
            var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
            spawner.Seed = 11;
            AddChild(game);
            RenderFeatures.DisableFromArgs(game);
            var viewport = GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
            while (spawner.ActiveEnemies.Count < Enemies)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            await Measure(WarmupSeconds, viewport);
            var (fps, cpu, gpu, worst) = await Measure(SampleSeconds, viewport);
            var adapter = RenderingServer.GetVideoAdapterName();
            GD.Print($"BENCHMARK {size.X}x{size.Y} on {adapter}: {fps:0.0} FPS, worst frame {worst:0.0} ms, " +
                     $"render CPU {cpu:0.00} ms, GPU {gpu:0.00} ms, {spawner.ActiveEnemies.Count} enemies, " +
                     $"{RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls, " +
                     $"{RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} primitives, " +
                     $"3D scale {GetViewport().Scaling3DScale:0.0}");
            GetNode<GameState>("/root/GameState").Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetNode<GameState>("/root/GameState").Quit(1);
        }
    }

    private async Task<(double Fps, double Cpu, double Gpu, double Worst)> Measure(double seconds, Rid viewport)
    {
        var frames = 0;
        var cpu = 0d;
        var gpu = 0d;
        var worst = 0d;
        var start = Time.GetTicksUsec();
        var last = start;
        while (Time.GetTicksUsec() - start < seconds * 1_000_000d)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var now = Time.GetTicksUsec();
            worst = Math.Max(worst, (now - last) / 1000d);
            last = now;
            cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport);
            gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
            frames++;
        }

        var elapsed = (Time.GetTicksUsec() - start) / 1_000_000d;
        return (frames / elapsed, cpu / frames, gpu / frames, worst);
    }

    /// <summary>One stage that keeps eight slow enemies on screen so none reaches the hero during the sample.</summary>
    private static DifficultyConfig BenchmarkConfig()
    {
        var stage = new DifficultyStageData
        {
            AtSeconds = 0, BudgetMin = 4, BudgetMax = 6, Population = Enemies, RespawnDelay = 0.6f, ApproachTime = 60f,
            Unlocks = new Godot.Collections.Array<string> { "Tap", "Chord" }
        };
        return new DifficultyConfig { Stages = new Godot.Collections.Array<DifficultyStageData> { stage } };
    }

    private static Vector2I ParseSize()
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            var parts = argument.Split('x');
            if (parts.Length == 2 && int.TryParse(parts[0], out var width) && int.TryParse(parts[1], out var height))
            {
                return new Vector2I(width, height);
            }
        }

        return new Vector2I(1920, 1080);
    }
}
