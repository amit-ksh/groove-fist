using Godot;

namespace RoninRumble.Fx;

public partial class DamageFlash : ColorRect
{
    private static readonly StringName Strength = new("strength");
    private ShaderMaterial _material = null!;
    private Polygon2D _left = null!;
    private Polygon2D _right = null!;
    private Vector2 _origin;
    private float _remaining;

    [Export(PropertyHint.Range, "0.1,0.6,0.05")] public float DurationSeconds { get; set; } = 0.45f;

    /// <summary>Vignette strength with "Reduce flashes" on (GDD 14).</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float ReducedStrength { get; set; } = 0.3f;

    private float _peak = 1f;

    public override void _Ready()
    {
        _material = (ShaderMaterial)Material;
        _left = GetNode<Polygon2D>("LeftHalf");
        _right = GetNode<Polygon2D>("RightHalf");
        SetProcess(false);
    }

    public void Flash(Vector2 heartCenter, bool terminal)
    {
        GetParent<CanvasLayer>().Layer = terminal ? 2 : 0;
        ProcessMode = terminal ? ProcessModeEnum.Always : ProcessModeEnum.Pausable;
        _remaining = DurationSeconds;
        _peak = GetNode<RoninRumble.Core.SettingsService>("/root/Settings").CurrentSettings.ReduceFlashes ? ReducedStrength : 1f;
        _origin = heartCenter;
        Animate(0);
        Show();
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _remaining -= (float)delta;
        if (_remaining <= 0)
        {
            Hide();
            SetProcess(false);
            return;
        }

        Animate(1f - _remaining / DurationSeconds);
    }

    private void Animate(float progress)
    {
        const float separation = 20f;
        const float fall = 72f;
        const float lift = 38f;
        var offset = new Vector2(separation * progress, (fall * progress - lift) * progress);
        _left.Position = _origin + new Vector2(-offset.X, offset.Y);
        _right.Position = _origin + offset;
        _left.Rotation = -progress;
        _right.Rotation = progress;
        _left.Modulate = _right.Modulate = new Color(1, 1, 1, 1 - progress);
        _material.SetShaderParameter(Strength, (1f - progress) * _peak);
    }
}