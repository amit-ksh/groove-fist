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
        var scale = RenderScale.For((int)viewport.GetVisibleRect().Size.Y);
        viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
        viewport.Scaling3DScale = scale;
    }
}
