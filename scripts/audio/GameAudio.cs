using Godot;
using RoninRumble.Audio.Core;
using RoninRumble.Core;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Audio;

/// <summary>Turns gameplay events into sound effects and music state for one run.</summary>
public partial class GameAudio : Node
{
    private const double ArmorBreakPitch = 0.8;
    private const double DecoyPassPitch = 1.5;
    private const double SummonPitch = 0.7;

    private EnemySpawner _spawner = null!;
    private DifficultyDirector _director = null!;
    private GameController _game = null!;
    private Events _events = null!;
    private SfxPlayer _sfx = null!;
    private MusicDirector _music = null!;
    private int _streakNote;
    private int _lives = RunState.StartingLives;
    private int _wave = 1;
    private bool _overdrive;

    public override void _Ready()
    {
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _director = GetNode<DifficultyDirector>("%DifficultyDirector");
        _game = GetNode<GameController>("%GameController");
        _events = GetNode<Events>("/root/Events");
        _sfx = GetNode<SfxPlayer>("/root/SfxPlayer");
        _music = GetNode<MusicDirector>("/root/MusicDirector");
        _spawner.SpawnWarningChanged += OnSpawnWarning;
        _spawner.EnemySpawned += Attach;
        _spawner.EnemyRemoved += Detach;
        _spawner.DecoyPassed += OnDecoyPassed;
        _game.Struck += OnStruck;
        _game.Missed += OnMissed;
        _director.WaveChanged += OnWaveChanged;
        _events.RunStateChanged += OnRunStateChanged;
        _events.StreakMilestoneReached += OnMilestone;
        _music.StartRun();
    }

    public override void _ExitTree()
    {
        _spawner.SpawnWarningChanged -= OnSpawnWarning;
        _spawner.EnemySpawned -= Attach;
        _spawner.EnemyRemoved -= Detach;
        _spawner.DecoyPassed -= OnDecoyPassed;
        _game.Struck -= OnStruck;
        _game.Missed -= OnMissed;
        _director.WaveChanged -= OnWaveChanged;
        _events.RunStateChanged -= OnRunStateChanged;
        _events.StreakMilestoneReached -= OnMilestone;
        foreach (var enemy in _spawner.ActiveEnemies)
        {
            Detach(enemy);
        }
    }

    /// <summary>Overdrive filters the music and brings in the Peak layer.</summary>
    public void SetOverdrive(bool active)
    {
        _overdrive = active;
        _music.SetState(_wave, _lives, _overdrive);
    }

    private void Attach(EnemyController enemy)
    {
        enemy.SummonRequested += OnSummon;
        if (enemy.Definition.IsBoss)
        {
            _music.PlayStinger(Stinger.Warden);
        }
    }

    private void Detach(EnemyController enemy) => enemy.SummonRequested -= OnSummon;

    private void OnSummon(EnemyController summoner) => _sfx.Play(SfxId.SpawnTell, SummonPitch);

    private void OnSpawnWarning(Vector3? lane)
    {
        if (lane.HasValue)
        {
            _sfx.Play(SfxId.SpawnTell, jitter: true);
        }
    }

    /// <summary>Every hit rings a note a semitone up the streak; the slash itself follows the strike.</summary>
    private void OnStruck(EnemyController enemy, Judgment judgment, bool killed)
    {
        _sfx.Play(SfxId.KeyCorrect, SoundRules.GlyphPitch(_streakNote++ % (SoundRules.MaxGlyphSemitones + 1)));
        var heavy = judgment == Judgment.Perfect || killed && enemy.Definition.Phases > 1;
        _sfx.Play(SoundRules.SlashFor(heavy, Lanes.IsDiagonal(enemy.Lane)), jitter: true);
        if (killed)
        {
            _sfx.Play(SfxId.EnemyPop, jitter: true);
        }
        else
        {
            _sfx.Play(SfxId.SlashHeavy, ArmorBreakPitch, jitter: true);
        }
    }

    private void OnMissed(int? lane)
    {
        _streakNote = 0;
        _sfx.Play(SfxId.KeyWrong);
    }

    private void OnDecoyPassed(EnemyController enemy) => _sfx.Play(SfxId.SpawnTell, DecoyPassPitch);

    private void OnWaveChanged(RhythmWave settings)
    {
        _wave = settings.Wave;
        _music.SetState(_wave, _lives, _overdrive);
        _music.PlayStinger(Stinger.WaveUp);
    }

    private void OnRunStateChanged(RunState state)
    {
        if (state.Lives < _lives)
        {
            _streakNote = 0;
            _sfx.Play(SfxId.HitTaken);
        }

        if (state.Lives != _lives)
        {
            _lives = state.Lives;
            _music.SetState(_wave, _lives, _overdrive);
        }
    }

    private void OnMilestone(int streak) => _music.PlayStinger(Stinger.Milestone);
}
