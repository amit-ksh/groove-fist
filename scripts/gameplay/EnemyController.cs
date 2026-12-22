using System;
using System.Collections.Generic;
using Godot;
using RoninRumble.Fx;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Gameplay;

/// <summary>
/// One gang member walking in on the beat (GDD 5–7). Its position is a pure function of the conductor's clock: a
/// straight line from where it set out to the ring, reached exactly at its arrival time, so arrivals never drift.
/// It is struck, knocked back to return later, passes (decoys), or strikes the hero once the late window closes.
/// </summary>
public partial class EnemyController : CharacterBody3D
{
    /// <summary>The hero's ring (Player.tscn TargetRing): enemies touch it on their beat.</summary>
    public const float RingRadius = 2.4f;

    private const float ReferenceWalkSpeed = 2.2f;
    private const float MinWalkScale = 0.6f;
    private const float MaxWalkScale = 2.2f;
    private const float KnockbackDistance = 4.5f;

    /// <summary>
    /// A press is judged from its key-down but processed once the chord window closes, so an enemy waits this long past
    /// the late limit before striking; a key-down inside the window always still finds it.
    /// </summary>
    public const double ContactGraceSeconds = RoninRumble.Inputs.InputFrameBuffer.ChordWindowSeconds + 0.03;

    private readonly Dictionary<PackedScene, ModelView> _models = new();
    private Node3D _modelRoot = null!;
    private ModelView? _model;
    private Vector3 _modelRootScale;
    private RhythmConductor _conductor = null!;
    private Node3D _hero = null!;
    private Vector3 _from;
    private float _fromDistance;
    private double _departTime;
    private double _lateLimit;
    private bool _isActive;
    private double _summonLeft;
    private double _stepAccumulated;

    public event Action<EnemyController>? Defeated;
    public event Action<EnemyController>? Contacted;
    public event Action<EnemyController>? Passed;
    public event Action<EnemyController>? Staggered;
    public event Action<EnemyController>? SummonRequested;

    public int Id { get; private set; }
    public EnemyDefinition Definition { get; private set; } = null!;
    public int Lane { get; private set; }
    public double ArrivalBeat { get; private set; }
    public double ArrivalTime { get; private set; }
    public int HitsLeft { get; private set; }
    public bool IsActive => _isActive;
    public bool IsDecoy => Definition.IsDecoy;

    public override void _Ready()
    {
        _modelRoot = GetNode<Node3D>("Model");
        _modelRootScale = _modelRoot.Scale;
        CollisionLayer = 0;
        CollisionMask = 0;
    }

    public void Deactivate()
    {
        _isActive = false;
        _model?.Animation?.Stop();
        Hide();
        SetProcess(false);
    }

    /// <summary>Sets out from <paramref name="distance"/> metres along <paramref name="lane"/> to reach the ring on <paramref name="arrivalBeat"/>.</summary>
    public void Activate(int id, EnemyDefinition definition, int lane, double arrivalBeat, float distance,
        RhythmConductor conductor, Node3D hero, double lateLimit, int hits)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(conductor);
        ArgumentNullException.ThrowIfNull(hero);
        Id = id;
        Definition = definition;
        _conductor = conductor;
        _hero = hero;
        _lateLimit = lateLimit;
        HitsLeft = Math.Max(1, hits);
        _summonLeft = definition.SummonInterval;
        _isActive = true;
        Show();
        SetProcess(true);
        UseModel(definition);
        _modelRoot.Scale = _modelRootScale * definition.ModelScale;
        _model!.Armor?.Show();
        SetOut(lane, arrivalBeat, distance);
    }

    public override void _Process(double delta)
    {
        if (!_isActive)
        {
            return;
        }

        // Walk cycles step on twos like the hero (HeroAnimator.StepSeconds).
        _stepAccumulated += delta;
        if (_stepAccumulated >= HeroAnimator.StepSeconds)
        {
            _model?.Animation?.Advance(_stepAccumulated);
            _stepAccumulated = 0d;
        }

        var now = _conductor.Now;
        if (Definition.SummonInterval > 0f && (_summonLeft -= delta) <= 0d)
        {
            _summonLeft = Definition.SummonInterval;
            if (_model?.Animation is { } caster && caster.HasAnimation("Cast"))
            {
                caster.Play("Cast");
                caster.Queue("Walk");
            }

            SummonRequested?.Invoke(this);
        }

        if (now > ArrivalTime + _lateLimit + ContactGraceSeconds)
        {
            _isActive = false;
            if (IsDecoy)
            {
                Passed?.Invoke(this);
            }
            else
            {
                Contacted?.Invoke(this);
            }

            return;
        }

        Place(now);
    }

    /// <summary>A landed strike. Returns true if it was the last hit; otherwise the enemy is knocked back.</summary>
    public bool Hit(double returnBeats, int nextLane)
    {
        if (!_isActive)
        {
            return false;
        }

        HitsLeft--;
        if (HitsLeft <= 0)
        {
            _isActive = false;
            Defeated?.Invoke(this);
            return true;
        }

        _model?.Armor?.Hide();
        SetOut(nextLane, ArrivalBeat + returnBeats, RingRadius + KnockbackDistance);
        Staggered?.Invoke(this);
        return false;
    }

    /// <summary>Signed seconds from arrival: negative while it is still walking in.</summary>
    public double OffsetFrom(double time) => time - ArrivalTime;

    private void SetOut(int lane, double arrivalBeat, float distance)
    {
        Lane = Lanes.Wrap(lane);
        ArrivalBeat = arrivalBeat;
        ArrivalTime = _conductor.Clock.TimeOf(arrivalBeat);
        _departTime = _conductor.Now;
        _fromDistance = Math.Max(distance, RingRadius + 0.5f);
        var (x, z) = Lanes.Direction(Lane);
        var outward = new Vector3(x, 0f, z);
        _from = _hero.GlobalPosition + outward * _fromDistance;
        _modelRoot.Rotation = new Vector3(0f, Mathf.Atan2(-outward.X, -outward.Z), 0f);
        var seconds = Math.Max(0.05, ArrivalTime - _departTime);
        var speed = (float)((_fromDistance - RingRadius) / seconds);
        _model?.Animation?.Play("Walk");
        if (_model?.Animation is { } animation)
        {
            animation.SpeedScale = Math.Clamp(speed / ReferenceWalkSpeed, MinWalkScale, MaxWalkScale);
        }

        UpdateAttire();
        Place(_conductor.Now);
    }

    /// <summary>Linear from the start point to the ring, continuing past it (into the hero) after the beat.</summary>
    private void Place(double now)
    {
        var span = Math.Max(1e-4, ArrivalTime - _departTime);
        var t = (float)((now - _departTime) / span);
        var distance = Mathf.Lerp(_fromDistance, RingRadius, t);
        var (x, z) = Lanes.Direction(Lane);
        GlobalPosition = _hero.GlobalPosition + new Vector3(x, 0f, z) * Math.Max(distance, 0.6f);
    }

    /// <summary>The lane's keys dress the jacket: one colour for a straight lane, two halves for a diagonal.</summary>
    private void UpdateAttire()
    {
        var keys = Lanes.Keys(Lane);
        SetAttireColor(_model?.Left, keys[0]);
        SetAttireColor(_model?.Right, keys[^1]);
    }

    private static void SetAttireColor(ShaderMaterial? material, RoninRumble.Inputs.GameKey key)
    {
        if (material is null)
        {
            return;
        }

        var appearance = KeyPalette.Get(key);
        ToonMaterials.SetTint(material, new Color(appearance.Red, appearance.Green, appearance.Blue));
    }

    /// <summary>Shows the definition's model, instantiating it once per pooled enemy and model.</summary>
    private void UseModel(EnemyDefinition definition)
    {
        var scene = definition.Model ?? throw new ArgumentException($"{definition.EnemyName} has no model.", nameof(definition));
        if (_model?.Scene == scene)
        {
            return;
        }

        if (_model is not null)
        {
            _model.Animation?.Stop();
            _model.Root.Hide();
        }

        if (!_models.TryGetValue(scene, out var view))
        {
            var root = scene.Instantiate<Node3D>();
            _modelRoot.AddChild(root);
            var (left, right) = ToonMaterials.Apply(root);
            var animation = root.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
            if (animation is not null)
            {
                animation.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            }

            if (animation?.HasAnimation("Walk") == true)
            {
                animation.GetAnimation("Walk").LoopMode = Animation.LoopModeEnum.Linear;
            }

            var armor = root.FindChildren("*Armor", nameof(MeshInstance3D), true, false);
            view = new ModelView(scene, root, left, right, animation, armor.Count > 0 ? (MeshInstance3D)armor[0] : null);
            _models[scene] = view;
        }

        view.Root.Show();
        _model = view;
    }

    private sealed record ModelView(
        PackedScene Scene,
        Node3D Root,
        ShaderMaterial? Left,
        ShaderMaterial? Right,
        AnimationPlayer? Animation,
        MeshInstance3D? Armor);
}
