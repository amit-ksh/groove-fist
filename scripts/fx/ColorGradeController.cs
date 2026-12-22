using Godot;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Fx;

/// <summary>
/// ART_STYLE "Night" and "Crimson" grades, cross-faded over 0.4 s. Crimson shows during Overdrive and at
/// one life. It recolours the arena's light, ambient, background, backdrop and fog only: the toon shader ignores light colour,
/// so the hero, enemies and combo tags keep their key colours and stay readable.
/// </summary>
public partial class ColorGradeController : Node
{
    private const float FadeSeconds = 0.4f;

    private static readonly Color CrimsonLight = new(1f, 0.42f, 0.46f);
    private static readonly Color CrimsonAmbient = new(0.78f, 0.24f, 0.3f);
    private static readonly Color CrimsonBackground = new(0.17f, 0.025f, 0.05f);
    private static readonly Color CrimsonFog = new(0.4f, 0.05f, 0.09f);
    private static readonly Color CrimsonSky = new(1f, 0.36f, 0.4f);

    private DirectionalLight3D _light = null!;
    private Environment _environment = null!;
    private StandardMaterial3D _sky = null!;
    private OverdriveController _overdrive = null!;
    private Events _events = null!;
    private Color _nightLight;
    private Color _nightAmbient;
    private Color _nightBackground;
    private Color _nightFog;
    private Color _nightSky;
    private Tween? _fade;
    private float _weight;
    private bool _lastLife;

    /// <summary>0 = Night, 1 = Crimson.</summary>
    public float Weight => _weight;

    public override void _Ready()
    {
        var arena = GetNode<Node3D>("%Arena");
        _light = arena.GetNode<DirectionalLight3D>("DirectionalLight3D");
        var world = arena.GetNode<WorldEnvironment>("WorldEnvironment");
        // The Environment is shared with the menu's arena; grade a private copy.
        _environment = (Environment)world.Environment.Duplicate();
        world.Environment = _environment;
        // The sky backdrop is unshaded, so it is tinted directly (also a private copy).
        var backdrop = arena.GetNode<MeshInstance3D>("Backdrop");
        _sky = (StandardMaterial3D)backdrop.GetSurfaceOverrideMaterial(0).Duplicate();
        backdrop.SetSurfaceOverrideMaterial(0, _sky);
        _nightLight = _light.LightColor;
        _nightAmbient = _environment.AmbientLightColor;
        _nightBackground = _environment.BackgroundColor;
        _nightFog = _environment.FogLightColor;
        _nightSky = _sky.AlbedoColor;
        _overdrive = GetNode<OverdriveController>("%Overdrive");
        _events = GetNode<Events>("/root/Events");
        _overdrive.ActiveChanged += OnOverdriveChanged;
        _events.RunStateChanged += OnRunStateChanged;
    }

    public override void _ExitTree()
    {
        _overdrive.ActiveChanged -= OnOverdriveChanged;
        _events.RunStateChanged -= OnRunStateChanged;
    }

    private void OnOverdriveChanged(bool active) => Refresh();

    private void OnRunStateChanged(RunState state)
    {
        var lastLife = state.Lives == 1;
        if (lastLife != _lastLife)
        {
            _lastLife = lastLife;
            Refresh();
        }
    }

    private void Refresh()
    {
        var target = _overdrive.IsActive || _lastLife ? 1f : 0f;
        _fade?.Kill();
        _fade = CreateTween();
        // 0.4 real seconds: tweens run on game time, which Overdrive has already slowed when this fires.
        _fade.TweenMethod(Callable.From<float>(Apply), _weight, target, FadeSeconds * (float)Engine.TimeScale);
    }

    private void Apply(float weight)
    {
        _weight = weight;
        _light.LightColor = _nightLight.Lerp(CrimsonLight, weight);
        _environment.AmbientLightColor = _nightAmbient.Lerp(CrimsonAmbient, weight);
        _environment.BackgroundColor = _nightBackground.Lerp(CrimsonBackground, weight);
        _environment.FogLightColor = _nightFog.Lerp(CrimsonFog, weight);
        _sky.AlbedoColor = _nightSky.Lerp(_nightSky * CrimsonSky, weight);
    }
}
