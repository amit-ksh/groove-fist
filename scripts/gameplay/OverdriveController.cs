using System;
using Godot;
using RoninRumble.Audio;
using RoninRumble.Audio.Core;
using RoninRumble.Core;
using RoninRumble.Fx;
using RoninRumble.Gameplay.Core;
using RoninRumble.Ui;

namespace RoninRumble.Gameplay;

/// <summary>
/// GDD 9.3 Overdrive: owns the meter and the game's base time scale (hit-stop returns to it), and turns
/// the score multiplier, music filter, hero glow and crimson grade on and off together.
/// </summary>
public partial class OverdriveController : Node
{
    private readonly OverdriveMeter _meter = new();
    private EnemySpawner _spawner = null!;
    private ScoreManager _score = null!;
    private HudController _hud = null!;
    private GameAudio _audio = null!;
    private HeroAnimator _hero = null!;
    private CombatFeedback _combat = null!;
    private Events _events = null!;
    private RunState? _run;

    public event Action<bool>? ActiveChanged;

    public bool IsActive => _meter.IsActive;
    public OverdriveMeter Meter => _meter;

    /// <summary>The time scale the game should run at when no hit-stop is in progress.</summary>
    public double BaseTimeScale => _meter.IsActive ? OverdriveMeter.TimeScale : 1d;

    public override void _Ready()
    {
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _score = GetNode<ScoreManager>("%ScoreManager");
        _hud = GetNode<HudController>("%Hud");
        _audio = GetNode<GameAudio>("%GameAudio");
        _hero = GetNode<HeroAnimator>("%Player");
        _combat = GetNode<CombatFeedback>("%CombatFeedback");
        _events = GetNode<Events>("/root/Events");
        _spawner.EnemyDefeated += OnDefeated;
        _events.GameOver += OnGameOver;
        UpdateHud();
    }

    public void Initialize(RunState run)
    {
        ArgumentNullException.ThrowIfNull(run);
        _run = run;
        _run.MistakeMade += OnMistake;
    }

    public override void _ExitTree()
    {
        _spawner.EnemyDefeated -= OnDefeated;
        _events.GameOver -= OnGameOver;
        if (_run is not null)
        {
            _run.MistakeMade -= OnMistake;
        }

        // Time scale is global: never leak the slow-motion into the menu or the next run.
        Engine.TimeScale = 1d;
        _hero.SetOverdriveGlow(false);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("overdrive") || inputEvent is InputEventKey { Echo: true } ||
            _run is null || _run.IsGameOver)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (_meter.TryActivate())
        {
            SetActive(true);
        }
    }

    public override void _Process(double delta)
    {
        if (!_meter.IsActive)
        {
            return;
        }

        // Eight seconds of real time: undo whatever time scale (Overdrive or hit-stop) shaped delta.
        if (_meter.Tick(delta / Math.Max(Engine.TimeScale, 0.01)))
        {
            SetActive(false);
        }

        UpdateHud();
    }

    private void OnDefeated(EnemyController enemy)
    {
        if (!enemy.IsDecoy)
        {
            _meter.RecordKill(enemy.Combo.GlyphCount);
            UpdateHud();
        }
    }

    private void OnMistake()
    {
        if (_meter.End())
        {
            SetActive(false);
        }
    }

    private void OnGameOver(RunState run)
    {
        if (_meter.End())
        {
            SetActive(false);
        }
    }

    private void SetActive(bool active)
    {
        _score.IsOverdriveActive = active;
        if (!_combat.IsSlowingTime)
        {
            Engine.TimeScale = BaseTimeScale;
        }

        _audio.SetOverdrive(active);
        _hero.SetOverdriveGlow(active);
        if (active)
        {
            GetNode<SfxPlayer>("/root/SfxPlayer").Play(SfxId.OverdriveOn);
        }

        UpdateHud();
        ActiveChanged?.Invoke(active);
    }

    private void UpdateHud() => _hud.SetOverdrive(_meter.DisplayFraction, _meter.IsFull, _meter.IsActive);
}
