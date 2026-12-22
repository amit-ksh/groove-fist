using Godot;

namespace RoninRumble.Core;

public partial class MainController : Node3D
{
    private Node3D _backdrop = null!;

    public override void _Ready()
    {
        GetTree().Paused = false;
        GetNode<GameState>("/root/GameState").IsPaused = false;
        _backdrop = GetNode<Node3D>("Backdrop");
        GetNode<Audio.MusicDirector>("/root/MusicDirector").PlayMenu();
    }

    public override void _Process(double delta) => _backdrop.RotateY((float)(delta * 0.025d));
}