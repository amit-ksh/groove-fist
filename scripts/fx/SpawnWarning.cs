using Godot;
using RoninRumble.Gameplay;

namespace RoninRumble.Fx;

public partial class SpawnWarning : Node3D
{
    private const float RailHeight = 0.64f;
    private const float RailInset = 0.15f;
    private const float Length = 6f;
    private const float PulseDepth = 0.65f;
    private readonly StandardMaterial3D _glow = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = new Color("ffcb6a"),
        EmissionEnabled = true,
        Emission = new Color("ff8f35")
    };
    private EnemySpawner _spawner = null!;
    private MeshInstance3D _horizontal = null!;
    private MeshInstance3D _vertical = null!;
    private readonly Node3D _chevrons = new();
    private Vector3 _lane;
    private float _edge;
    private float _elapsed;

    public override void _Ready()
    {
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _edge = GetNode<MeshInstance3D>("%Arena/Floor").GetAabb().Size.X * 0.5f + RailInset;
        _horizontal = CreateStrip();
        _vertical = CreateStrip();
        _vertical.Rotation = Vector3.Up * Mathf.Pi * 0.5f;
        AddChild(_chevrons);
        for (var i = 0; i < 2; i++)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                var stroke = CreateStrip(_chevrons);
                stroke.Position = new Vector3(side * 0.38f, 0, i * 0.78f);
                stroke.Rotation = Vector3.Up * (side * 0.65f);
                stroke.Scale = new Vector3(1.1f, 1, 0.55f);
            }
        }
        _spawner.SpawnWarningChanged += OnWarningChanged;
        OnWarningChanged(null);
    }

    public override void _ExitTree() => _spawner.SpawnWarningChanged -= OnWarningChanged;

    public override void _Process(double delta)
    {
        _elapsed = Mathf.Min(1f, _elapsed + (float)(delta / EnemySpawner.WarningSeconds));
        var pulse = Mathf.Sin(_elapsed * Mathf.Tau);
        _glow.EmissionEnergyMultiplier = 1f + 4f * pulse * pulse + 2f * _elapsed;
        _chevrons.Position = -_lane * (1.85f + PulseDepth * pulse * pulse);
    }

    private MeshInstance3D CreateStrip(Node3D? parent = null)
    {
        var strip = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(1, 0.14f, 0.38f), Material = _glow },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        (parent ?? this).AddChild(strip);
        return strip;
    }

    private void OnWarningChanged(Vector3? direction)
    {
        Visible = direction.HasValue;
        SetProcess(Visible);
        if (direction is not { } lane)
        {
            return;
        }

        _elapsed = 0;
        _lane = lane;
        _chevrons.Rotation = Vector3.Up * Mathf.Atan2(-lane.X, -lane.Z);
        _chevrons.Position = -lane * 1.85f;
        var x = Mathf.Sign(lane.X);
        var z = Mathf.Sign(lane.Z);
        Position = new Vector3(x * _edge, RailHeight, z * _edge);
        var length = x * z == 0 ? Length : Length * 0.5f;
        _horizontal.Visible = z != 0;
        _vertical.Visible = x != 0;
        _horizontal.Scale = _vertical.Scale = new Vector3(length, 1, 1);
        _horizontal.Position = Vector3.Left * (x * length * 0.5f);
        _vertical.Position = Vector3.Forward * (z * length * 0.5f);
    }
}