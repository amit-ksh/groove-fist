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
    // tools/models/build_models.py ATTACK_IMPACT: the frame the enemy's blow lands.
    private const double AttackImpactSeconds = 0.2;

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
    // Seconds into the attack swing, or negative when not attacking.
    private double _attackElapsed = -1d;
    private double _attackSeconds;

    private enum Stride
    {
        Cruise,
        Paused,
        Dash
    }

    public event Action<EnemyController>? Defeated;
    /// <summary>The enemy reached the hero: its blow lands now (decoys just walk through).</summary>
    public event Action<EnemyController>? Contacted;
    /// <summary>The swing after a landed blow has played out; the enemy can leave the street.</summary>
    public event Action<EnemyController>? AttackFinished;
    public event Action<EnemyController, double>? HoldStarted;
    public event Action<EnemyController>? HoldEnded;
    public event Action<EnemyController>? PhaseBroken;
    public event Action<EnemyController>? SummonRequested;

    public int Id { get; private set; }
    public EnemyDefinition Definition { get; private set; } = null!;
    public Combo Combo { get; private set; } = null!;
    /// <summary>The key that starts what is left to type: the current phase's first key.</summary>
    public GameKey FirstKey => _expectedPhases.Count == 0
        ? default
        : LeadKey(_expectedPhases[Math.Min(_matcher?.CurrentPhaseIndex ?? 0, _expectedPhases.Count - 1)]);
    public bool IsAttacking => _attackElapsed >= 0d;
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

    /// <summary>Adds the first key of every phase still to come, so no other enemy can start with one of them.</summary>
    public void AddLeadKeys(ISet<GameKey> keys)
    {
        for (var phase = _matcher?.CurrentPhaseIndex ?? 0; phase < _expectedPhases.Count; phase++)
        {
            keys.Add(LeadKey(_expectedPhases[phase]));
        }
    }

    public void Deactivate()
    {
        _isActive = false;
        _attackElapsed = -1d;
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
        if (!IsAttacking && (!_isActive || _matcher is null))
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

        if (IsAttacking)
        {
            UpdateAttack(delta);
        }

        if (_isActive && _matcher is not null)
        {
            HandleResult(_matcher.Tick(Time.GetTicksUsec() / 1_000_000.0));
        }
    }

    /// <summary>
    /// The swing: the enemy can still be cut down during the wind-up; at the impact frame the blow lands
    /// (Contacted), and the enemy leaves once the follow-through has played (AttackFinished).
    /// </summary>
    private void UpdateAttack(double delta)
    {
        _attackElapsed += delta;
        if (_isActive && _attackElapsed >= AttackImpactSeconds)
        {
            _isActive = false;
            HasStartedCombo = false;
            UpdateHold();
            _tag.SetTargeted(false);
            Contacted?.Invoke(this);
        }
        else if (!_isActive && _attackElapsed >= _attackSeconds)
        {
            _attackElapsed = -1d;
            AttackFinished?.Invoke(this);
        }
    }

    private void StartAttack()
    {
        Velocity = Vector3.Zero;
        var animation = _model!.Animation!;
        animation.SpeedScale = 1f;
        animation.Play("Attack");
        _attackSeconds = animation.GetAnimation("Attack").Length;
        _attackElapsed = 0d;
        _stepAccumulated = 0d;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_isActive || _target is null || IsAttacking)
        {
            return;
        }

        _elapsedApproachSeconds += delta;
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

        var toTarget = _target.GlobalPosition - GlobalPosition;
        toTarget.Y = 0f;
        var distance = toTarget.Length();
        if (distance <= ContactDistance)
        {
            if (IsDecoy || _model?.Animation?.HasAnimation("Attack") != true)
            {
                // Decoys walk through the hero harmlessly.
                _isActive = false;
                Contacted?.Invoke(this);
            }
            else
            {
                StartAttack();
            }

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
        if (_expectedPhases.Count == 0 || _expectedPhases[0].Elements.Count == 0)
        {
            throw new ArgumentException("An enemy combo must contain at least one input.", nameof(combo));
        }

        _target = target;
        Position = spawnPosition;
        CollisionLayer = _activeCollisionLayer;
        CollisionMask = _activeCollisionMask;
        _matcher = new ComboMatcher(combo);
        _elapsedApproachSeconds = 0d;
        _attackElapsed = -1d;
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

        if (IsAttacking)
        {
            // Knocked out of the wind-up: walk back in.
            _attackElapsed = -1d;
            _model?.Animation?.Play("Walk");
            SetWalkSpeed(_stride == Stride.Dash ? _plan.DashSpeed : _plan.CruiseSpeed);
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

    private static GameKey LeadKey(ComboPhase phase) => phase.Elements[0] switch
    {
        Tap tap => tap.Key,
        Chord chord => chord.Keys[0],
        Hold hold => hold.Key,
        Mash mash => mash.Key,
        _ => throw new NotSupportedException("Unsupported combo element type.")
    };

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