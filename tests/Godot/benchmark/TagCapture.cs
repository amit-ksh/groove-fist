using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using GrooveFist.Combos;
using GrooveFist.Core;
using GrooveFist.Gameplay;
using GrooveFist.Gameplay.Core;

namespace GrooveFist.Tests;

/// <summary>
/// Windowed close look at one targeted tag in a real run, for reviewing glyph art (chords, holds, mashes):
/// Godot --path . tests/Godot/benchmark/TagCapture.tscn -- out=C:/path/prefix size=1280x720
///     save=user://capture-save.json settings=user://capture-settings.json
/// </summary>
public partial class TagCapture : Node
{
    private string _prefix = "user://tag";

    public override async void _Ready()
    {
        var state = GetNode<GameState>("/root/GameState");
        try
        {
            var size = new Vector2I(1280, 720);
            foreach (var argument in OS.GetCmdlineUserArgs())
            {
                if (argument.StartsWith("out=", StringComparison.Ordinal))
                {
                    _prefix = argument[4..];
                }
                else if (argument.StartsWith("size=", StringComparison.Ordinal) && argument[5..].Split('x') is { Length: 2 } parts)
                {
                    size = new Vector2I(int.Parse(parts[0]), int.Parse(parts[1]));
                }
            }

            DisplayServer.WindowSetSize(size);
            state.Setup = RunSetup.Default;
            var game = GD.Load<PackedScene>("res://scenes/game/Game.tscn").Instantiate();
            AddChild(game);
            var spawner = game.GetNode<EnemySpawner>("EnemySpawner");
            while (spawner.ActiveEnemies.Count == 0)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            spawner.SetSpawningEnabled(false);
            game.GetNode<Control>("DebugOverlay/Hud/HintLabel").Hide();
            var enemy = spawner.ActiveEnemies.First();
            enemy.GlobalPosition = new Vector3(0f, enemy.GlobalPosition.Y, 4f);
            var combo = new Combo(new[]
            {
                new ComboPhase(new ComboElement[]
                {
                    new Tap(GameKey.Up), new Chord(new[] { GameKey.Left, GameKey.A }), new Chord(new[] { GameKey.B, GameKey.D })
                })
            }, ComboModifier.None, false);
            enemy.Tag.Bind(combo);
            enemy.Tag.SetTargeted(true);
            GetTree().Paused = true;
            await Wait(0.3);
            await Save("chord");
            GetTree().Paused = false;
            state.Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            state.Quit(1);
        }
    }

    private async Task Save(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_prefix}-{name}.png");
    }

    private SignalAwaiter Wait(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds, true, false, true), SceneTreeTimer.SignalName.Timeout);
}
