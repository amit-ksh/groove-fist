using Godot;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;
using RoninRumble.Ui;

namespace RoninRumble.Fx;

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
    private const float BossShakeFactor = 4f;
    private const double FinisherSlowScale = 0.3;
    private const ulong FinisherSlowUsec = 500_000;
    private const float FinisherSeconds = 1.2f;
    private const float FinisherSize = 15f;
    private static readonly StringName Age = new("age");
    private readonly HitStopWindow _hitStop = new();
    private readonly (MeshInstance3D Mesh, float Age)[] _strikes = new (MeshInstance3D, float)[StrikeCapacity];
    private readonly (Label3D Symbol, CpuParticles3D Puff, float Age)[] _pops = new (Label3D, CpuParticles3D, float)[PopCapacity];
    private int _nextStrike;
    private MeshInstance3D _finisher = null!;
    private float _finisherAge = FinisherSeconds;
    private ulong _finisherSlowUntil;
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
    private RoninRumble.Core.SettingsService _settings = null!;
    private float _shakeRemaining;
    private float _shakeDuration;
    private float _shakeStrength;
    private float _fumbleRemaining;
    private ColorRect _impact = null!;
    private ulong _impactUntil;
    private bool _reduceFlashes;
    private const ulong ImpactUsec = 80_000;
    private const float ImpactAlpha = 0.2f;
    private const int BigKillGlyphs = 4;
    private readonly StandardMaterial3D _red = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoColor = new Color("ff3b5cc0")
    };

    [Export] public Shader StrikeShader { get; set; } = null!;
    [Export] public Shader FinisherShader { get; set; } = null!;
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
        _settings = GetNode<RoninRumble.Core.SettingsService>("/root/Settings");
        _settings.Changed += ApplySettings;
        CreateEffects();
        ApplySettings(_settings.CurrentSettings);
        _spawner.EnemySpawned += AttachTag;
        _spawner.EnemyRemoved += DetachTag;
        _spawner.EnemyDefeated += OnDefeated;
        _game.MissedWithoutTarget += Fumble;
        _hud.HeartLost += OnHeartLost;
        SetProcess(false);
    }

    public override void _ExitTree()
    {
        _settings.Changed -= ApplySettings;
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

    /// <summary>Hit-stop or the boss finisher's slow motion is holding time; Overdrive must not override it.</summary>
    /// <summary>GDD 14: shake slider 0-100% and the flash-reduction toggle.</summary>
    private void ApplySettings(RoninRumble.Core.GameSettings settings)
    {
        _reduceFlashes = settings.ReduceFlashes;
        ShakeScale = (float)settings.ShakeScale;
        ((ShaderMaterial)((PlaneMesh)_finisher.Mesh).Material).SetShaderParameter("intensity", settings.ReduceFlashes ? 0.35f : 1f);
    }

    public bool IsSlowingTime => _hitStop.Active || _finisherSlowUntil > Time.GetTicksUsec();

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
        var smear = new ShaderMaterial { Shader = StrikeShader };
        smear.SetShaderParameter("brush", GD.Load<Texture2D>("res://assets/textures/brush.png"));
        var plane = new PlaneMesh { Size = new Vector2(8, 8), Material = smear };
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

        _finisher = new MeshInstance3D
        {
            Name = "Finisher", Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new PlaneMesh { Size = new Vector2(FinisherSize, FinisherSize), Material = new ShaderMaterial { Shader = FinisherShader } }
        };
        AddChild(_finisher);

        // The impact frame: a brief warm wash over the whole screen on a Perfect kill, under the HUD.
        var layer = new CanvasLayer { Name = "ImpactLayer", Layer = 0 };
        _impact = new ColorRect { Name = "Impact", Color = new Color(1f, 0.9f, 0.72f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _impact.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_impact);
        AddChild(layer);

        var mint = new Color("ffc861");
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
        // The impact frame marks the big kills: long combos and multi-phase enemies.
        if ((enemy.Combo.GlyphCount >= BigKillGlyphs || enemy.Definition.Phases > 1) && !_reduceFlashes)
        {
            _impactUntil = Time.GetTicksUsec() + ImpactUsec;
            _impact.Color = _impact.Color with { A = ImpactAlpha };
        }

        _hitStop.Start(Time.GetTicksUsec(), enemy.Combo.GlyphCount);
        Engine.TimeScale = SlowScale;
        // ART_STYLE section 6: multi-phase kills (Brute, Warden) shake harder than a normal kill.
        var factor = enemy.Definition.IsBoss ? BossShakeFactor : enemy.Definition.Phases > 1 ? HeavyShakeFactor : 1f;
        Shake(KillShakeSeconds * factor, KillShakeStrength * factor);
        if (enemy.Definition.IsBoss)
        {
            StartFinisher();
        }
    }

    /// <summary>Boss kill: the full-circle sweep and shockwave around the hero, then half a second of slow motion.</summary>
    private void StartFinisher()
    {
        _finisherAge = 0f;
        _finisher.GlobalPosition = _player.GlobalPosition + Vector3.Up * 0.08f;
        _finisher.SetInstanceShaderParameter(Age, 0f);
        _finisher.Show();
        _finisherSlowUntil = Time.GetTicksUsec() + FinisherSlowUsec;
        SetProcess(true);
    }

    private double RestingScale() =>
        _finisherSlowUntil > Time.GetTicksUsec() ? _overdrive.BaseTimeScale * FinisherSlowScale : _overdrive.BaseTimeScale;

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
        var slowed = _finisherSlowUntil != 0;
        _finisherSlowUntil = 0;
        if (_hitStop.Cancel() || slowed)
        {
            Engine.TimeScale = _overdrive.BaseTimeScale;
        }
        _shakeRemaining = 0;
        SetOffset(0, 0);
        _fumbleRemaining = 0;
        _impactUntil = 0;
        if (_impact is not null)
        {
            _impact.Color = _impact.Color with { A = 0f };
        }

        _bodyMesh.MaterialOverlay = null;
        _body.Transform = _bodyRest;
    }

    public override void _Process(double delta)
    {
        if (_hitStop.Expire(Time.GetTicksUsec()))
        {
            Engine.TimeScale = RestingScale();
        }
        else if (_finisherSlowUntil != 0 && !_hitStop.Active && _finisherSlowUntil <= Time.GetTicksUsec())
        {
            _finisherSlowUntil = 0;
            Engine.TimeScale = _overdrive.BaseTimeScale;
        }

        if (_impactUntil != 0)
        {
            var left = (long)_impactUntil - (long)Time.GetTicksUsec();
            _impact.Color = _impact.Color with { A = left > 0 ? ImpactAlpha * left / ImpactUsec : 0f };
            _impactUntil = left > 0 ? _impactUntil : 0;
        }

        var dt = (float)delta;
        UpdateMotion(dt);
        var active = UpdateEffects(dt);
        SetProcess(active || _hitStop.Active || _finisherSlowUntil != 0 || _shakeRemaining > 0 || _fumbleRemaining > 0 ||
                   _impactUntil != 0);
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

        if (_finisherAge < FinisherSeconds)
        {
            _finisherAge += dt;
            _finisher.SetInstanceShaderParameter(Age, _finisherAge);
            _finisher.Visible = _finisherAge < FinisherSeconds;
            active |= _finisher.Visible;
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