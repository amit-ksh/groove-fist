using Godot;
using RoninRumble.Fx.Core;

namespace RoninRumble.Fx;

/// <summary>Autoload: applies <see cref="RenderScale"/> to the main viewport whenever the window resizes.</summary>
public partial class RenderScaler : Node
{
    public override void _Ready()
    {
        GetViewport().SizeChanged += Apply;
        Apply();
    }

    private void Apply()
    {
        var viewport = GetViewport();
        // The window's real pixel height: with canvas_items stretch the visible rect is the 1280x720 UI base size.
        var scale = RenderScale.For(GetWindow().Size.Y);
        viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
        viewport.Scaling3DScale = scale;
    }
}
