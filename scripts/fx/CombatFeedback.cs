using Godot;
using PulseRonin.Gameplay;
using PulseRonin.Gameplay.Core;
using PulseRonin.Ui;

namespace PulseRonin.Fx;

public partial class CombatFeedback : Node3D
{
    private const float KillShakeSeconds = 0.06f;
    private const float DamageShakeSeconds = 0.25f;
    private const float FumbleSeconds = 0.2f;
    private const float StrikeSeconds = 0.32f;
    private const float PopSeconds = 0.22f;
    private const float PopScale = 1.3f;
    private const float PopRiseSpeed = 4f;
    private const float StrikeHeight = 0.85f;
    private const float ShakeFrequency = 145f;
    private const float StumbleAngle = 0.65f;
    private const int StrikeCapacity = 8;
    private const int PopCapacity = StrikeCapacity * 2;
    private const double SlowScale = 0.05;
    private const float HeavyShakeFactor = 2.5f;
    private static readonly StringName Age = new("age");
    private readonly HitStopWindow _hitStop = new();
    private readonly (MeshInstance3D Mesh, float Age)[] _strikes = new (MeshInstance3D, float)[StrikeCapacity];
    private readonly (Label3D Symbol, CpuParticles3D Puff, float Age)[] _pops = new (Label3D, CpuParticles3D, float)[PopCapacity];
    private int _nextStrike;
    private int _nextPop;
    private EnemySpawner _spawner = null!;
    private Node3D _player = null!;
    private Node3D _body = null!;
    private MeshInstance3D _bodyMesh = null!;
    private Transform3D _bodyRest;
    private Camera3D _camera = null!;
    private Vector2 _cameraRest;
    private DamageFlash _damage = null!;
    private GameController _game = null!;
    private HudController _hud = null!;
    private OverdriveController _overdrive = null!;
    private float _shakeRemaining;
    private float _shakeDuration;
    private float _shakeStrength;
    private float _fumbleRemaining;
    private readonly StandardMaterial3D _red = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = new Color("ff3b5cc0")
    };

    [Export] public Shader StrikeShader { get; set; } = null!;
    [Export] public float KillShakeStrength { get; set; } = 0.14f;
    [Export] public float DamageShakeStrength { get; set; } = 0.36f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float ShakeScale { get; set; } = 1f;

    public override void _Ready()
    {
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _player = GetNode<Node3D>("%Player");
        _body = _player.GetNode<Node3D>("Facing/Body");
        _bodyMesh = (MeshInstance3D)_body.FindChildren("*", nameof(MeshInstance3D), true, false)[0];
        _bodyRest = _body.Transform;
        _camera = GetViewport().GetCamera3D();
        _cameraRest = new Vector2(_camera.HOffset, _camera.VOffset);
        _damage = GetNode<DamageFlash>("%Damage");
        _game = GetNode<GameController>("%GameController");
        _hud = GetNode<HudController>("%Hud");
        _overdrive = GetNode<OverdriveController>("%Overdrive");
        CreateEffects();
        _spawner.EnemySpawned += AttachTag;
        _spawner.EnemyRemoved += DetachTag;
        _spawner.EnemyDefeated += OnDefeated;
        _game.MissedWithoutTarget += Fumble;
        _hud.HeartLost += OnHeartLost;
        SetProcess(false);
    }

    public override void _ExitTree()
    {
        ResetMotion();
        _game.MissedWithoutTarget -= Fumble;
        _hud.HeartLost -= OnHeartLost;
        _spawner.EnemySpawned -= AttachTag;
        _spawner.EnemyRemoved -= DetachTag;
        _spawner.EnemyDefeated -= OnDefeated;
        foreach (var enemy in _spawner.ActiveEnemies)
        {
            DetachTag(enemy);
        }
    }

    public bool IsHitStopActive => _hitStop.Active;

    public override void _Notification(int what)
    {
        if (what == NotificationPaused && _camera is not null)
        {
            ResetMotion();
        }
    }

    private void AttachTag(EnemyController enemy)
    {
        enemy.Tag.GlyphCleared += Pop;
        enemy.Tag.Fumbled += Fumble;
        enemy.PhaseBroken += OnPhaseBroken;
    }

    private void DetachTag(EnemyController enemy)
    {
        enemy.Tag.GlyphCleared -= Pop;
        enemy.Tag.Fumbled -= Fumble;
        enemy.PhaseBroken -= OnPhaseBroken;
    }

    private void CreateEffects()
    {
        var plane = new PlaneMesh { Size = new Vector2(8, 8), Material = new ShaderMaterial { Shader = StrikeShader } };
        for (var i = 0; i < _strikes.Length; i++)
        {
            var mesh = new MeshInstance3D
            {
                Name = $"Strike{i}", Mesh = plane, Visible = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            AddChild(mesh);
            _strikes[i] = (mesh, StrikeSeconds);
        }

        var mint = new Color("4dff88");
        var spark = new BoxMesh
        {
            Size = new Vector3(0.12f, 0.12f, 0.12f),
            Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = mint }
        };
        for (var i = 0; i < _pops.Length; i++)
        {
            var symbol = new Label3D
            {
                Name = $"Pop{i}", Visible = false, Modulate = mint, OutlineSize = 8,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, RenderPriority = 2
            };
            var puff = new CpuParticles3D
            {
                Amount = 7, Lifetime = PopSeconds, OneShot = true, Emitting = false, Explosiveness = 1f,
                Mesh = spark, Spread = 180, Gravity = Vector3.Zero, InitialVelocityMin = 3, InitialVelocityMax = 6,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            AddChild(symbol);
            AddChild(puff);
            _pops[i] = (symbol, puff, PopSeconds);
        }
    }

    private void Pop(Label3D source)
    {
        ref var pop = ref _pops[_nextPop];
        _nextPop = (_nextPop + 1) % _pops.Length;
        pop.Age = 0;
        pop.Symbol.GlobalPosition = pop.Puff.GlobalPosition = source.GlobalPosition;
        pop.Symbol.Text = source.Text;
        pop.Symbol.FontSize = source.FontSize;
        pop.Symbol.PixelSize = source.PixelSize * source.GlobalBasis.Scale.Y;
        pop.Symbol.Scale = Vector3.One * PopScale;
        pop.Symbol.Show();
        pop.Puff.Restart();
        SetProcess(true);
    }

    private void Fumble()
    {
        _fumbleRemaining = FumbleSeconds;
        _bodyMesh.MaterialOverlay = _red;
        SetProcess(true);
    }

    private void OnDefeated(EnemyController enemy)
    {
        Strike(enemy);
        _hitStop.Start(Time.GetTicksUsec(), enemy.Combo.GlyphCount);
        Engine.TimeScale = SlowScale;
        // ART_STYLE section 6: multi-phase kills (Brute) shake harder than a normal kill.
        Shake(KillShakeSeconds, KillShakeStrength * (enemy.Definition.Phases > 1 ? HeavyShakeFactor : 1f));
    }

    /// <summary>Brute armour shattering: an impact burst and a kill-sized shake, without hit-stop.</summary>
    private void OnPhaseBroken(EnemyController enemy)
    {
        Strike(enemy);
        Shake(KillShakeSeconds, KillShakeStrength);
    }

    private void Strike(EnemyController enemy)
    {
        ref var strike = ref _strikes[_nextStrike];
        _nextStrike = (_nextStrike + 1) % _strikes.Length;
        strike.Age = 0;
        strike.Mesh.GlobalPosition = enemy.GlobalPosition + Vector3.Up * StrikeHeight;
        var direction = enemy.GlobalPosition - _player.GlobalPosition;
        strike.Mesh.Rotation = Vector3.Up * Mathf.Atan2(direction.X, direction.Z);
        strike.Mesh.SetInstanceShaderParameter(Age, 0f);
        strike.Mesh.Show();
        SetProcess(true);
    }

    private void OnHeartLost(Vector2 heartCenter, bool terminal)
    {
        _damage.Flash(heartCenter, terminal);
        Shake(DamageShakeSeconds, DamageShakeStrength);
    }

    private void Shake(float duration, float strength)
    {
        _shakeDuration = _shakeRemaining = duration;
        _shakeStrength = strength * ShakeScale;
        SetOffset(_shakeStrength, 0);
        SetProcess(true);
    }

    private void SetOffset(float x, float y)
    {
        _camera.HOffset = _cameraRest.X + x;
        _camera.VOffset = _cameraRest.Y + y;
    }

    private void ResetMotion()
    {
        // Hit-stop returns to the base scale, which Overdrive may have changed meanwhile.
        if (_hitStop.Cancel())
        {
            Engine.TimeScale = _overdrive.BaseTimeScale;
        }
        _shakeRemaining = 0;
        SetOffset(0, 0);
        _fumbleRemaining = 0;
        _bodyMesh.MaterialOverlay = null;
        _body.Transform = _bodyRest;
    }

    public override void _Process(double delta)
    {
        if (_hitStop.Expire(Time.GetTicksUsec()))
        {
            Engine.TimeScale = _overdrive.BaseTimeScale;
        }

        var dt = (float)delta;
        UpdateMotion(dt);
        var active = UpdateEffects(dt);
        SetProcess(active || _hitStop.Active || _shakeRemaining > 0 || _fumbleRemaining > 0);
    }

    private void UpdateMotion(float dt)
    {
        if (_shakeRemaining > 0)
        {
            _shakeRemaining = Mathf.Max(0, _shakeRemaining - dt);
            var amplitude = _shakeStrength * _shakeRemaining / _shakeDuration;
            var phase = (_shakeDuration - _shakeRemaining) * ShakeFrequency;
            SetOffset(Mathf.Cos(phase) * amplitude, Mathf.Sin(phase * 0.7f) * amplitude);
        }

        if (_fumbleRemaining > 0)
        {
            _fumbleRemaining = Mathf.Max(0, _fumbleRemaining - dt);
            var remaining = _fumbleRemaining / FumbleSeconds;
            var angle = Mathf.Sin((1f - remaining) * Mathf.Tau) * remaining * StumbleAngle;
            _body.Transform = _bodyRest.Rotated(Vector3.Back, angle);
            if (remaining == 0)
            {
                _bodyMesh.MaterialOverlay = null;
            }
        }
    }

    private bool UpdateEffects(float dt)
    {
        var active = false;
        for (var i = 0; i < _strikes.Length; i++)
        {
            ref var strike = ref _strikes[i];
            if (strike.Age >= StrikeSeconds)
            {
                continue;
            }
            strike.Age += dt;
            strike.Mesh.SetInstanceShaderParameter(Age, strike.Age);
            strike.Mesh.Visible = strike.Age < StrikeSeconds;
            active |= strike.Mesh.Visible;
        }

        for (var i = 0; i < _pops.Length; i++)
        {
            ref var pop = ref _pops[i];
            if (pop.Age >= PopSeconds)
            {
                continue;
            }
            pop.Age += dt;
            var progress = Mathf.Min(1, pop.Age / PopSeconds);
            pop.Symbol.GlobalPosition += Vector3.Up * (dt * PopRiseSpeed);
            pop.Symbol.Scale = Vector3.One * Mathf.Max(0.001f, PopScale * (1f - progress * progress));
            pop.Symbol.Visible = progress < 1;
            active |= pop.Symbol.Visible;
        }

        return active;
    }
}