using Godot;
using PulseRonin.Audio.Core;
using PulseRonin.Combos;
using PulseRonin.Core;
using PulseRonin.Gameplay;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Audio;

/// <summary>Turns gameplay events into sound effects and music state for one run.</summary>
public partial class GameAudio : Node
{
    private const float HoldChargeEndPitch = 1.5f;
    private const double ArmorBreakPitch = 0.8;
    private const double DecoyPassPitch = 1.5;
    private const double SummonPitch = 0.7;

    private EnemySpawner _spawner = null!;
    private DifficultyDirector _director = null!;
    private GameController _game = null!;
    private Events _events = null!;
    private SfxPlayer _sfx = null!;
    private MusicDirector _music = null!;
    private AudioStreamPlayer _holdCharge = null!;
    private Tween? _holdTween;
    private int _clearedGlyphs;
    private int _lives = RunState.StartingLives;
    private int _tier = 1;
    private bool _overdrive;

    public override void _Ready()
    {
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _director = GetNode<DifficultyDirector>("%DifficultyDirector");
        _game = GetNode<GameController>("%GameController");
        _events = GetNode<Events>("/root/Events");
        _sfx = GetNode<SfxPlayer>("/root/SfxPlayer");
        _music = GetNode<MusicDirector>("/root/MusicDirector");
        _holdCharge = GetNode<AudioStreamPlayer>("HoldCharge");
        _spawner.SpawnWarningChanged += OnSpawnWarning;
        _spawner.EnemySpawned += Attach;
        _spawner.EnemyRemoved += Detach;
        _spawner.EnemyDefeated += OnDefeated;
        _spawner.EnemyContacted += OnContacted;
        _game.MissedWithoutTarget += OnWrongKey;
        _director.TierChanged += OnTierChanged;
        _events.RunStateChanged += OnRunStateChanged;
        _events.StreakMilestoneReached += OnMilestone;
        _music.StartRun();
    }

    public override void _ExitTree()
    {
        _spawner.SpawnWarningChanged -= OnSpawnWarning;
        _spawner.EnemySpawned -= Attach;
        _spawner.EnemyRemoved -= Detach;
        _spawner.EnemyDefeated -= OnDefeated;
        _spawner.EnemyContacted -= OnContacted;
        _game.MissedWithoutTarget -= OnWrongKey;
        _director.TierChanged -= OnTierChanged;
        _events.RunStateChanged -= OnRunStateChanged;
        _events.StreakMilestoneReached -= OnMilestone;
        foreach (var enemy in _spawner.ActiveEnemies)
        {
            Detach(enemy);
        }
    }

    /// <summary>Overdrive (Step 13) filters the music and brings in the Peak layer.</summary>
    public void SetOverdrive(bool active)
    {
        _overdrive = active;
        _music.SetState(_tier, _lives, _overdrive);
    }

    private void Attach(EnemyController enemy)
    {
        enemy.Tag.GlyphCleared += OnGlyphCleared;
        enemy.Tag.Fumbled += OnWrongKey;
        enemy.HoldStarted += OnHoldStarted;
        enemy.HoldEnded += OnHoldEnded;
        enemy.PhaseBroken += OnPhaseBroken;
        enemy.SummonRequested += OnSummon;
        if (enemy.Definition.IsBoss)
        {
            _music.PlayStinger(Stinger.Warden);
        }
    }

    private void Detach(EnemyController enemy)
    {
        enemy.Tag.GlyphCleared -= OnGlyphCleared;
        enemy.Tag.Fumbled -= OnWrongKey;
        enemy.HoldStarted -= OnHoldStarted;
        enemy.HoldEnded -= OnHoldEnded;
        enemy.PhaseBroken -= OnPhaseBroken;
        enemy.SummonRequested -= OnSummon;
    }

    private void OnSummon(EnemyController summoner) => _sfx.Play(SfxId.SpawnTell, SummonPitch);

    private void OnSpawnWarning(Vector3? lane)
    {
        if (lane.HasValue)
        {
            _sfx.Play(SfxId.SpawnTell, jitter: true);
        }
    }

    private void OnGlyphCleared(Label3D symbol) => _sfx.Play(SfxId.KeyCorrect, SoundRules.GlyphPitch(_clearedGlyphs++));

    private void OnWrongKey()
    {
        _clearedGlyphs = 0;
        _sfx.Play(SfxId.KeyWrong);
    }

    private void OnDefeated(EnemyController enemy)
    {
        _clearedGlyphs = 0;
        _sfx.Play(SoundRules.SlashFor(enemy.Combo.GlyphCount, enemy.Combo.HasChord), jitter: true);
        _sfx.Play(SfxId.EnemyPop, jitter: true);
        if (enemy.IsDecoy)
        {
            _sfx.Play(SfxId.KeyWrong);
        }
    }

    private void OnContacted(EnemyController enemy)
    {
        if (enemy.IsDecoy)
        {
            _sfx.Play(SfxId.SpawnTell, DecoyPassPitch);
        }
    }

    private void OnPhaseBroken(EnemyController enemy) => _sfx.Play(SfxId.SlashHeavy, ArmorBreakPitch, jitter: true);

    private void OnHoldStarted(EnemyController enemy, double seconds)
    {
        _holdTween?.Kill();
        _holdCharge.PitchScale = 1f;
        _holdCharge.Play();
        _holdTween = CreateTween();
        _holdTween.TweenProperty(_holdCharge, "pitch_scale", HoldChargeEndPitch, seconds);
    }

    private void OnHoldEnded(EnemyController enemy)
    {
        _holdTween?.Kill();
        _holdCharge.Stop();
    }

    private void OnTierChanged(TierSettings settings)
    {
        _tier = settings.Tier;
        _music.SetState(_tier, _lives, _overdrive);
        _music.PlayStinger(Stinger.TierUp);
    }

    private void OnRunStateChanged(RunState state)
    {
        if (state.Lives < _lives)
        {
            _sfx.Play(SfxId.HitTaken);
        }

        if (state.Lives != _lives)
        {
            _lives = state.Lives;
            _music.SetState(_tier, _lives, _overdrive);
        }
    }

    private void OnMilestone(int streak) => _music.PlayStinger(Stinger.Milestone);
}
