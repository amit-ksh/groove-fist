using Godot;
using RoninRumble.Fx.Core;

namespace RoninRumble.Fx;

/// <summary>
/// Autoload that applies <see cref="RenderScaleGovernor"/> to the main viewport. Only the 3D scene is
/// rendered at the reduced scale (FSR 1 upscaled); the UI always draws at native resolution.
/// </summary>
public partial class RenderScaler : Node
{
    private readonly RenderScaleGovernor _governor = new();
    private Viewport _viewport = null!;
    private Rid _viewportRid;
    private ulong _lastFrameUsec;

    public float Scale => _governor.Scale;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _viewport = GetViewport();
        _viewportRid = _viewport.GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(_viewportRid, true);
        _lastFrameUsec = Time.GetTicksUsec();
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        var realDelta = (now - _lastFrameUsec) / 1_000_000d;
        _lastFrameUsec = now;
        if (!_governor.Sample(RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewportRid), realDelta))
        {
            return;
        }

        var scale = _governor.Scale;
        _viewport.Scaling3DMode = scale < RenderScaleGovernor.MaxScale
            ? Viewport.Scaling3DModeEnum.Fsr
            : Viewport.Scaling3DModeEnum.Bilinear;
        _viewport.Scaling3DScale = scale;
    }
}
