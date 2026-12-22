using System;
using System.Collections.Generic;
using Godot;
using RoninRumble.Combos;
using RoninRumble.Fx;
using RoninRumble.Gameplay.Core;
using RoninRumble.Inputs;

namespace RoninRumble.Gameplay;

public partial class EnemyController : CharacterBody3D
{
    private const float ContactDistance = 0.95f;
    private const float ReferenceWalkSpeed = 2.2f;
    private const float MinWalkScale = 0.75f;
    private const float MaxWalkScale = 2f;
    private const float TargetedSpeedFactor = 0.85f;
    private const float TagClearance = 0.6f;

    private readonly Dictionary<PackedScene, ModelView> _models = new();
    private ComboTagView _tag = null!;
    private Node3D _modelRoot = null!;
    private ModelView? _model;
    private Vector3 _modelRootScale;
    private uint _activeCollisionLayer;
    private uint _activeCollisionMask;
    private Node3D? _target;
    private ComboMatcher? _matcher;
    private IReadOnlyList<ComboPhase> _expectedPhases = Array.Empty<ComboPhase>();
    private ApproachPlan _plan;
    private float _pauseAtRemaining;
    private double _pauseLeft;
    private Stride _stride;
    private double _elapsedApproachSeconds;
    private bool _isActive;
    private bool _isHolding;
    private bool _isTargeted;
    private double _summonLeft;
    private double _stepAccumulated;

    private enum Stride
    {
        Cruise,
        Paused,
        Dash
    }

    public event Action<EnemyController>? Defeated;
    public event Action<EnemyController>? Contacted;
    public event Action<EnemyController, double>? HoldStarted;
    public event Action<EnemyController>? HoldEnded;
    public event Action<EnemyController>? PhaseBroken;
    public event Action<EnemyController>? SummonRequested;

    public int Id { get; private set; }
    public EnemyDefinition Definition { get; private set; } = null!;
    public Combo Combo { get; private set; } = null!;
    public GameKey FirstKey { get; private set; }
    public double ElapsedApproachSeconds => _elapsedApproachSeconds;
    public float EffectiveApproachTimeSeconds { get; private set; }
    public bool IsActive => _isActive;
    public bool HasStartedCombo { get; private set; }
    public bool IsDecoy => Definition.IsDecoy;
    public ComboTagView Tag => _tag;

    public override void _Ready()
    {
        _tag = GetNode<ComboTagView>("ComboTagView");
        _modelRoot = GetNode<Node3D>("Model");
        _modelRootScale = _modelRoot.Scale;
        _activeCollisionLayer = CollisionLayer;
        _activeCollisionMask = CollisionMask;
    }

    public void Deactivate()
    {
        _isActive = false;
        HasStartedCombo = false;
        _target = null;
        _matcher = null;
        Velocity = Vector3.Zero;
        CollisionLayer = 0;
        CollisionMask = 0;
        UpdateHold();
        _tag?.SetTargeted(false);
        _model?.Animation?.Stop();
        Hide();
        SetProcess(false);
        SetPhysicsProcess(false);
    }

    public override void _Process(double delta)
    {
        if (!_isActive || _matcher is null)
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

        HandleResult(_matcher.Tick(Time.GetTicksUsec() / 1_000_000.0));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_isActive || _target is null)
        {
            return;
        }

        _elapsedApproachSeconds += delta;        if (Definition.SummonInterval > 0f && (_summonLeft -= delta) <= 0d)
        {
            _summonLeft = Definition.SummonInterval;
            if (_model?.Animation is { } caster && caster.HasAnimation("Cast"))
            {
                caster.Play("Cast");
                caster.Queue("Walk");
            }

            SummonRequested?.Invoke(this);
        }

        var toTarget = _target.GlobalPosition - GlobalPosition;
        toTarget.Y = 0f;
        var distance = toTarget.Length();
        if (distance <= ContactDistance)
        {
            _isActive = false;
            Contacted?.Invoke(this);
            return;
        }

        if (_stride == Stride.Cruise && distance <= _pauseAtRemaining)
        {
            // The Dasher's telegraph: stop dead, then burst forward.
            _stride = Stride.Paused;
            _pauseLeft = _plan.PauseSeconds;
            SetWalkSpeed(0f);
        }

        if (_stride == Stride.Paused)
        {
            _pauseLeft -= delta;
            if (_pauseLeft > 0d)
            {
                Velocity = Vector3.Zero;
                return;
            }

            _stride = Stride.Dash;
            SetWalkSpeed(_plan.DashSpeed);
        }

        var speed = _stride == Stride.Dash ? _plan.DashSpeed : _plan.CruiseSpeed;
        Velocity = toTarget / distance * speed * (_isTargeted ? TargetedSpeedFactor : 1f);
        MoveAndSlide();
    }

    public void Activate(
        int id,
        EnemyDefinition definition,
        Combo combo,
        Vector3 spawnPosition,
        Node3D target,
        float approachTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(combo);
        ArgumentNullException.ThrowIfNull(target);
        if (!float.IsFinite(approachTimeSeconds) || approachTimeSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(approachTimeSeconds));
        }

        if (!float.IsFinite(definition.SpeedMultiplier) || definition.SpeedMultiplier <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Speed multiplier must be positive and finite.");
        }

        Id = id;
        Definition = definition;
        Combo = combo;
        _expectedPhases = combo.ExpectedInputs();
        FirstKey = GetFirstKey(_expectedPhases);
        _target = target;
        Position = spawnPosition;
        CollisionLayer = _activeCollisionLayer;
        CollisionMask = _activeCollisionMask;
        _matcher = new ComboMatcher(combo);
        _elapsedApproachSeconds = 0d;
        HasStartedCombo = false;
        _isTargeted = false;
        _summonLeft = definition.SummonInterval;
        _isActive = true;
        Velocity = Vector3.Zero;
        Show();
        SetProcess(true);
        SetPhysicsProcess(true);

        var displacement = target.GlobalPosition - GlobalPosition;
        displacement.Y = 0f;
        var approachDistance = MathF.Max(displacement.Length() - ContactDistance, 0f);
        _plan = ApproachPlan.Create(approachDistance, approachTimeSeconds, definition.SpeedMultiplier,
            definition.PauseAtFraction, definition.PauseSeconds, definition.DashMultiplier);
        EffectiveApproachTimeSeconds = _plan.TotalSeconds(approachDistance);
        _pauseAtRemaining = _plan.PauseSeconds > 0f ? approachDistance - _plan.PauseAtDistance + ContactDistance : -1f;
        _stride = Stride.Cruise;
        _modelRoot.Rotation = new Vector3(0f, Mathf.Atan2(displacement.X, displacement.Z), 0f);
        UseModel(definition);
        _modelRoot.Scale = _modelRootScale * definition.ModelScale;
        _tag.SetMinimumHeight(_model!.Height * _modelRoot.Scale.Y + TagClearance);
        _model!.Armor?.Show();
        _model.Animation?.Play("Walk");
        SetWalkSpeed(_plan.CruiseSpeed);

        _tag.Bind(combo);
        UpdateAttire();
    }

    public MatchResult Feed(InputFrame frame)
    {
        if (!_isActive || _matcher is null)
        {
            return MatchResult.None;
        }

        var result = _matcher.Feed(frame);
        HandleResult(result);
        return result;
    }

    public void SetTargeted(bool isTargeted)
    {
        _isTargeted = isTargeted && _isActive;
        _tag.SetTargeted(isTargeted);
    }

    private void SetWalkSpeed(float speed)
    {
        if (_model?.Animation is { } animation)
        {
            animation.SpeedScale = speed <= 0f ? 0f : Math.Clamp(speed / ReferenceWalkSpeed, MinWalkScale, MaxWalkScale);
        }
    }

    public void ApplyKnockback(float distanceFraction)
    {
        if (!_isActive || _target is null || !float.IsFinite(distanceFraction) || distanceFraction <= 0f)
        {
            return;
        }

        var awayFromTarget = GlobalPosition - _target.GlobalPosition;
        awayFromTarget.Y = 0f;
        if (awayFromTarget.LengthSquared() <= 0f)
        {
            return;
        }

        GlobalPosition += awayFromTarget.Normalized() * awayFromTarget.Length() * distanceFraction;
    }

    private void HandleResult(MatchResult result)
    {
        switch (result)
        {
            case MatchResult.PhaseCompleted:
                _model?.Armor?.Hide();
                PhaseBroken?.Invoke(this);
                goto case MatchResult.Progress;
            case MatchResult.Progress:
                HasStartedCombo = true;
                _tag.ShowProgress(_matcher!.CurrentPhaseIndex, _matcher.ElementIndex, _matcher.MashCount);
                UpdateAttire();
                break;
            case MatchResult.Failed:
                HasStartedCombo = false;
                _tag.ShowWrong(_matcher!.CurrentPhaseIndex, _matcher.ElementIndex);
                UpdateAttire();
                break;
            case MatchResult.Completed:
                HasStartedCombo = false;
                _isActive = false;
                _tag.ShowProgress(_matcher!.CurrentPhaseIndex, _matcher.ElementIndex, _matcher.MashCount);
                _tag.SetTargeted(false);
                UpdateHold();
                Defeated?.Invoke(this);
                return;
        }

        UpdateHold();
    }

    private void UpdateHold()
    {
        var holding = _isActive && _matcher?.IsHolding == true;
        if (holding == _isHolding)
        {
            return;
        }

        _isHolding = holding;
        if (holding)
        {
            HoldStarted?.Invoke(this, _matcher!.CurrentHoldSeconds);
        }
        else
        {
            HoldEnded?.Invoke(this);
        }
    }

    private void UpdateAttire()
    {
        if (_matcher is null ||
            _matcher.CurrentPhaseIndex >= _expectedPhases.Count ||
            _matcher.ElementIndex >= _expectedPhases[_matcher.CurrentPhaseIndex].Elements.Count)
        {
            return;
        }

        // Attire matches the pip as written on the tag, so a Mirror combo still has to be mirrored.
        var written = Combo.Phases[_matcher.CurrentPhaseIndex].Elements;
        var index = (Combo.Modifier & ComboModifier.Reverse) != 0 ? written.Count - 1 - _matcher.ElementIndex : _matcher.ElementIndex;
        var keys = GetElementKeys(written[index]);
        SetAttireColor(_model?.Left, keys[0]);
        SetAttireColor(_model?.Right, keys.Length > 1 ? keys[1] : keys[0]);
    }

    private static void SetAttireColor(ShaderMaterial? material, GameKey key)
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
            var height = 0f;
            foreach (var mesh in root.FindChildren("*", nameof(MeshInstance3D), true, false))
            {
                height = Math.Max(height, ((MeshInstance3D)mesh).GetAabb().End.Y);
            }

            view = new ModelView(scene, root, left, right, animation, armor.Count > 0 ? (MeshInstance3D)armor[0] : null, height);
            _models[scene] = view;
        }

        view.Root.Show();
        _model = view;
    }

    private static GameKey GetFirstKey(IReadOnlyList<ComboPhase> phases)
    {
        if (phases.Count == 0 || phases[0].Elements.Count == 0)
        {
            throw new ArgumentException("An enemy combo must contain at least one input.", nameof(phases));
        }

        return GetElementKeys(phases[0].Elements[0])[0];
    }

    private sealed record ModelView(
        PackedScene Scene,
        Node3D Root,
        ShaderMaterial? Left,
        ShaderMaterial? Right,
        AnimationPlayer? Animation,
        MeshInstance3D? Armor,
        float Height);

    private static GameKey[] GetElementKeys(ComboElement element) => element switch
    {
        Tap tap => new[] { tap.Key },
        Chord chord => new[] { chord.Keys[0], chord.Keys[1] },
        Hold hold => new[] { hold.Key },
        Mash mash => new[] { mash.Key },
        _ => throw new NotSupportedException("Unsupported combo element type.")
    };
}