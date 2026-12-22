using System;
using System.Collections.Generic;
using Godot;
using PulseRonin.Combos;
using PulseRonin.Fx;
using PulseRonin.Gameplay.Core;
using PulseRonin.Inputs;

namespace PulseRonin.Gameplay;

public partial class EnemyController : CharacterBody3D
{
    private const float ContactDistance = 0.95f;
    private const float ReferenceWalkSpeed = 2.2f;
    private const float MinWalkScale = 0.75f;
    private const float MaxWalkScale = 2f;

    private readonly Dictionary<PackedScene, ModelView> _models = new();
    private ComboTagView _tag = null!;
    private Node3D _modelRoot = null!;
    private ModelView? _model;
    private uint _activeCollisionLayer;
    private uint _activeCollisionMask;
    private Node3D? _target;
    private ComboMatcher? _matcher;
    private IReadOnlyList<ComboPhase> _expectedPhases = Array.Empty<ComboPhase>();
    private float _approachSpeed;
    private double _elapsedApproachSeconds;
    private bool _isActive;
    private bool _isHolding;

    public event Action<EnemyController>? Defeated;
    public event Action<EnemyController>? Contacted;
    public event Action<EnemyController, double>? HoldStarted;
    public event Action<EnemyController>? HoldEnded;

    public int Id { get; private set; }
    public EnemyDefinition Definition { get; private set; } = null!;
    public Combo Combo { get; private set; } = null!;
    public GameKey FirstKey { get; private set; }
    public double ElapsedApproachSeconds => _elapsedApproachSeconds;
    public float EffectiveApproachTimeSeconds { get; private set; }
    public bool IsActive => _isActive;
    public bool HasStartedCombo { get; private set; }
    public ComboTagView Tag => _tag;

    public override void _Ready()
    {
        _tag = GetNode<ComboTagView>("ComboTagView");
        _modelRoot = GetNode<Node3D>("Model");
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

        HandleResult(_matcher.Tick(Time.GetTicksUsec() / 1_000_000.0));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_isActive || _target is null)
        {
            return;
        }

        _elapsedApproachSeconds += delta;
        var toTarget = _target.GlobalPosition - GlobalPosition;
        toTarget.Y = 0f;
        var distance = toTarget.Length();
        if (distance <= ContactDistance)
        {
            _isActive = false;
            Contacted?.Invoke(this);
            return;
        }

        Velocity = toTarget / distance * _approachSpeed;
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
        EffectiveApproachTimeSeconds = approachTimeSeconds / definition.SpeedMultiplier;
        HasStartedCombo = false;
        _isActive = true;
        Velocity = Vector3.Zero;
        Show();
        SetProcess(true);
        SetPhysicsProcess(true);

        var displacement = target.GlobalPosition - GlobalPosition;
        displacement.Y = 0f;
        var approachDistance = MathF.Max(displacement.Length() - ContactDistance, 0f);
        _approachSpeed = approachDistance / approachTimeSeconds * definition.SpeedMultiplier;
        _modelRoot.Rotation = new Vector3(0f, Mathf.Atan2(displacement.X, displacement.Z), 0f);
        UseModel(definition);
        _model!.Animation?.Play("Walk");
        if (_model.Animation is { } animation)
        {
            animation.SpeedScale = Math.Clamp(_approachSpeed / ReferenceWalkSpeed, MinWalkScale, MaxWalkScale);
        }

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

    public void SetTargeted(bool isTargeted) => _tag.SetTargeted(isTargeted);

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
            case MatchResult.Progress:
            case MatchResult.PhaseCompleted:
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

        var element = _expectedPhases[_matcher.CurrentPhaseIndex].Elements[_matcher.ElementIndex];
        var keys = GetElementKeys(element);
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
            if (animation?.HasAnimation("Walk") == true)
            {
                animation.GetAnimation("Walk").LoopMode = Animation.LoopModeEnum.Linear;
            }

            view = new ModelView(scene, root, left, right, animation);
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
        PackedScene Scene, Node3D Root, ShaderMaterial? Left, ShaderMaterial? Right, AnimationPlayer? Animation);

    private static GameKey[] GetElementKeys(ComboElement element) => element switch
    {
        Tap tap => new[] { tap.Key },
        Chord chord => new[] { chord.Keys[0], chord.Keys[1] },
        Hold hold => new[] { hold.Key },
        Mash mash => new[] { mash.Key },
        _ => throw new NotSupportedException("Unsupported combo element type.")
    };
}