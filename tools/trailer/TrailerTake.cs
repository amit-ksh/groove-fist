using Godot;

namespace GrooveFist.Tools;

/// <summary>
/// Entry scene for recording the submission videos with Godot's Movie Maker (fixed 60 FPS, game audio to file):
/// Godot --path . --write-movie C:/out/take.avi --resolution 1920x1080 res://tools/trailer/TrailerTake.tscn --
///     take=gameplay|trailer save=user://take-save.json settings=user://take-settings.json
/// It hands over to <see cref="DemoPilot"/>, which lives on the root so it survives the scene changes of a real
/// session (title, menu, run, Game Over), then opens the real title screen.
/// </summary>
public partial class TrailerTake : Node
{
    public override void _Ready()
    {
        GetTree().Root.CallDeferred(Node.MethodName.AddChild, new DemoPilot());
        GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/main/Main.tscn");
    }
}
