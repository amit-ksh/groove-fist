using System;
using Godot;
using RoninRumble.Fx;

namespace RoninRumble.Gameplay;

/// <summary>Drives the hero model: palette, animation state machine and facing.</summary>
public partial class HeroAnimator : Node3D
{
    private const float BlendSeconds = 0.06f;
    private const float TurnRate = 14f;
    private const float RestRim = 0.13f;

    /// <summary>Poses are held for two 24 fps frames ("on twos"), the stepped motion of painted animation (ART_STYLE 11).</summary>
    public const double StepSeconds = 1d / 12d;
    private const float OverdriveRim = 0.5f;

    private static readonly StringName RimStrength = new("rim_strength");
    private static readonly StringName RimColor = new("rim_color");
    private static readonly Color RestRimColor = new("ff4fd8");
    private static readonly Color OverdriveRimColor = new("ff2a4d");

    private static readonly string[] States = { "Idle", "Dash", "Slash", "Spin", "Hit", "Whiff", "Death" };

    private AnimationTree _tree = null!;
    private AnimationNodeStateMachinePlayback _playback = null!;
    private Node3D _facing = null!;
    private MeshInstance3D _mesh = null!;
    private float _targetYaw;
    private double _stepAccumulated;

    public string CurrentState => _playback.GetCurrentNode();

    public override void _Ready()
    {
        _facing = GetNode<Node3D>("Facing");
        var model = GetNode<Node3D>("Facing/Body/Hero");
        ToonMaterials.Apply(model);
        _mesh = (MeshInstance3D)model.FindChildren("*", nameof(MeshInstance3D), true, false)[0];
        var player = model.GetNode<AnimationPlayer>("AnimationPlayer");
        player.GetAnimation("Idle").LoopMode = Animation.LoopModeEnum.Linear;

        var machine = new AnimationNodeStateMachine();
        foreach (var state in States)
        {
            machine.AddNode(state, new AnimationNodeAnimation { Animation = state });
        }

        Chain(machine, "Dash", "Slash");
        Chain(machine, "Slash", "Idle");
        Chain(machine, "Spin", "Idle");
        Chain(machine, "Hit", "Idle");
        Chain(machine, "Whiff", "Idle");

        // A sibling of the AnimationPlayer, so both resolve track paths from the model root.
        _tree = new AnimationTree
        {
            Name = "AnimationTree", TreeRoot = machine,
            CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual
        };
        model.AddChild(_tree);
        _tree.AnimPlayer = _tree.GetPathTo(player);
        _tree.Active = true;
        _playback = (AnimationNodeStateMachinePlayback)_tree.Get("parameters/playback");
        Begin("Idle");
    }

    public override void _Process(double delta)
    {
        _stepAccumulated += delta;
        if (_stepAccumulated >= StepSeconds)
        {
            _tree.Advance(_stepAccumulated);
            _stepAccumulated = 0d;
        }

        var yaw = _facing.Rotation.Y;
        var step = Mathf.AngleDifference(yaw, _targetYaw);
        if (Mathf.Abs(step) > 0.001f)
        {
            _facing.Rotation = new Vector3(0f, yaw + step * Math.Min(1f, (float)delta * TurnRate), 0f);
        }
    }

    /// <summary>Turns smoothly toward a world position; the model faces +Z.</summary>
    public void FaceToward(Vector3 worldPosition)
    {
        var direction = worldPosition - GlobalPosition;
        if (direction.X * direction.X + direction.Z * direction.Z > 0.0001f)
        {
            _targetYaw = Mathf.Atan2(direction.X, direction.Z);
        }
    }

    /// <summary>Kill animation: a dash into a slash, or a full spin for chord kills. Snaps to face the victim.</summary>
    public void Strike(Vector3 victimPosition, bool spin)
    {
        FaceToward(victimPosition);
        _facing.Rotation = new Vector3(0f, _targetYaw, 0f);
        Begin(spin ? "Spin" : "Dash");
    }

    public void PlayHit() => Begin("Hit");

    /// <summary>A wrong key: the blade cuts empty air and she overbalances. Cuts a finished slash short, never a hit.</summary>
    public void PlayWhiff()
    {
        if (CurrentState is not ("Hit" or "Death"))
        {
            Begin("Whiff");
        }
    }

    /// <summary>ART_STYLE section 7 Overdrive aura: a strong red rim on every toon surface of the hero.</summary>
    public void SetOverdriveGlow(bool on)
    {
        for (var surface = 0; surface < _mesh.GetSurfaceOverrideMaterialCount(); surface++)
        {
            if (_mesh.GetSurfaceOverrideMaterial(surface) is ShaderMaterial toon)
            {
                toon.SetShaderParameter(RimStrength, on ? OverdriveRim : RestRim);
                toon.SetShaderParameter(RimColor, on ? OverdriveRimColor : RestRimColor);
            }
        }
    }

    /// <summary>Death plays through the Game Over pause and holds its last pose.</summary>
    public void PlayDeath()
    {
        // The tree advances from this node's _Process, so both keep running through the Game Over pause.
        ProcessMode = ProcessModeEnum.Always;
        _tree.ProcessMode = ProcessModeEnum.Always;
        Begin("Death");
    }

    /// <summary>A new action shows on the very frame it starts; only the poses after it hold on twos.</summary>
    private void Begin(string state)
    {
        _playback.Start(state);
        _tree.Advance(0d);
        _stepAccumulated = 0d;
    }

    private static void Chain(AnimationNodeStateMachine machine, string from, string to) =>
        machine.AddTransition(from, to, new AnimationNodeStateMachineTransition
        {
            SwitchMode = AnimationNodeStateMachineTransition.SwitchModeEnum.AtEnd,
            AdvanceMode = AnimationNodeStateMachineTransition.AdvanceModeEnum.Auto,
            XfadeTime = BlendSeconds
        });
}
