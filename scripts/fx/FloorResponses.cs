using Godot;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Fx;

public partial class FloorResponses : Node
{
    private static readonly StringName RippleTime = new("ripple_time");
    private static readonly StringName SpawnRipple = new("spawn_ripple");
    private static readonly StringName SpawnColor = new("spawn_color");
    private static readonly StringName KillRipples = new("kill_ripples");

    private readonly Vector4[] _killRipples = new Vector4[8];
    private EnemySpawner _spawner = null!;
    private Node3D _player = null!;
    private MeshInstance3D _floor = null!;
    private ShaderMaterial _grid = null!;
    private float _halfExtent;
    private double _time;
    private float _expiry;
    private int _nextKill;

    [Export(PropertyHint.Range, "0.2,0.6,0.05")] public float SpawnDurationSeconds { get; set; } = 0.6f;
    [Export(PropertyHint.Range, "0.2,1.5,0.05")] public float KillDurationSeconds { get; set; } = 0.85f;

    public override void _Ready()
    {
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _player = GetNode<Node3D>("%Player");
        _floor = GetNode<MeshInstance3D>("%Arena/Floor");
        _halfExtent = _floor.GetAabb().Size.X * 0.5f;
        _grid = (ShaderMaterial)_floor.GetSurfaceOverrideMaterial(0);
        _spawner.EnemySpawned += OnEnemySpawned;
        _spawner.EnemyDefeated += OnEnemyDefeated;
        SetProcess(false);
    }

    public override void _ExitTree()
    {
        if (_spawner is not null)
        {
            _spawner.EnemySpawned -= OnEnemySpawned;
            _spawner.EnemyDefeated -= OnEnemyDefeated;
        }
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var active = _time < _expiry;
        _grid.SetShaderParameter(RippleTime, active ? (float)_time : -1f);
        if (!active)
        {
            SetProcess(false);
        }
    }

    private void OnEnemySpawned(EnemyController enemy)
    {
        var offset = _floor.ToLocal(enemy.GlobalPosition) - _floor.ToLocal(_player.GlobalPosition);
        var direction = new Vector2(offset.X, offset.Z);
        var extent = Mathf.Max(Mathf.Abs(direction.X), Mathf.Abs(direction.Y));
        if (Mathf.IsZeroApprox(extent))
        {
            return;
        }

        var edge = direction * (_halfExtent / extent);
        var key = KeyPalette.Get(Lanes.Keys(enemy.Lane)[0]);
        _grid.SetShaderParameter(SpawnColor, new Color(key.Red, key.Green, key.Blue));
        _grid.SetShaderParameter(SpawnRipple, StartRipple(edge, SpawnDurationSeconds));
    }

    private void OnEnemyDefeated(EnemyController enemy)
    {
        var hero = _floor.ToLocal(_player.GlobalPosition);
        _killRipples[_nextKill] = StartRipple(new Vector2(hero.X, hero.Z), KillDurationSeconds);
        _nextKill = (_nextKill + 1) % _killRipples.Length;
        _grid.SetShaderParameter(KillRipples, _killRipples);
    }

    private Vector4 StartRipple(Vector2 origin, float duration)
    {
        var end = (float)_time + duration;
        _expiry = Mathf.Max(_expiry, end);
        SetProcess(true);
        return new Vector4(origin.X, origin.Y, end, duration);
    }
}