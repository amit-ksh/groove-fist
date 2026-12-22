using System;
using System.Collections.Generic;
using System.Linq;
using RoninRumble.Gameplay.Core;
using RoninRumble.Ui;
using Godot;

namespace RoninRumble.Gameplay;

public partial class DifficultyDirector : Node
{
    /// <summary>Banner names for enemy types (GDD 7), keyed by EnemyDefinition.EnemyName.</summary>
    private static readonly Dictionary<string, string> BannerNames = new()
    {
        ["Gremlin"] = "PUNKS", ["Dasher"] = "RUNNERS", ["Brute"] = "BRUISERS", ["Splitter"] = "TWINS",
        ["Ghost"] = "PHANTOMS - LET THEM PASS", ["Warden"] = "THE WARDEN"
    };

    private WaveClock _clock = null!;
    private WaveTable _waveTable = null!;
    private HudController _hud = null!;
    private double _bannerSecondsRemaining;
    private int _lastProgressPercent = -1;
    private string[][] _enemyTypes = Array.Empty<string[]>();
    private int _wardenEveryWaves;

    [Export] public DifficultyConfig Config { get; set; } = null!;

    public event Action<RhythmWave>? WaveChanged;

    public RhythmWave CurrentSettings { get; private set; }

    /// <summary>While held the wave clock stops (Practice, the tutorial, the start countdown). F2 still skips.</summary>
    public bool Held { get; set; }
    public int CurrentWave => _clock.CurrentWave;

    public bool IsWardenWave(int wave) => _wardenEveryWaves > 0 && wave % _wardenEveryWaves == 0;

    /// <summary>Enemy names the current wave may spawn; waves past the configured ones keep the last list.</summary>
    public IReadOnlyList<string> CurrentEnemyTypes => TypesFor(CurrentWave);

    /// <summary>Every wave's enemy names, copied out of the resource once (no Godot collections at run time).</summary>
    public IReadOnlyList<IReadOnlyList<string>> AllEnemyTypes => _enemyTypes;
    public double WaveProgress => _clock.Progress;

    public IReadOnlyList<string> TypesFor(int wave) => _enemyTypes[Math.Min(wave, _enemyTypes.Length) - 1];

    public RhythmWave SettingsFor(int wave) => _waveTable.Get(wave);

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(Config);
        if (Config.Waves.Count == 0)
        {
            throw new InvalidOperationException("DifficultyConfig must contain at least one wave.");
        }

        var waveData = Config.Waves;
        var waves = new RhythmWave[waveData.Count];
        _enemyTypes = new string[waveData.Count][];
        _wardenEveryWaves = Config.WardenEveryWaves;
        for (var index = 0; index < waves.Length; index++)
        {
            var data = waveData[index] ?? throw new InvalidOperationException($"Difficulty wave {index + 1} is missing.");
            _enemyTypes[index] = data.EnemyTypes.ToArray();
            waves[index] = new RhythmWave(data.Wave, data.Bpm, data.ApproachBeats, data.NotesPerBar, data.OffbeatChance,
                data.DoubleChance, data.DiagonalChance, data.MaxOnScreen);
        }

        _waveTable = new WaveTable(waves);
        var setup = GetNode<RoninRumble.Core.GameState>("/root/GameState").Setup;
        _clock = new WaveClock(WaveClock.DefaultWaveDurationSeconds, setup.StartWave);
        Held = setup.HoldsWave;
        _clock.WaveChanged += OnWaveChanged;
        _hud = GetNode<HudController>("%Hud");
        CurrentSettings = _waveTable.Get(_clock.CurrentWave);
        UpdateWaveHud();
    }

    public override void _Process(double delta)
    {
        if (!Held)
        {
            _clock.Advance(delta);
        }

        UpdateWaveHud();

        if (_bannerSecondsRemaining > 0d)
        {
            _bannerSecondsRemaining -= delta;
            if (_bannerSecondsRemaining <= 0d)
            {
                _hud.HideWaveBanner();
            }
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
#if DEBUG
        if (inputEvent is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F2 })
        {
            _clock.SkipWave();
            GetViewport().SetInputAsHandled();
        }
#endif
    }

    private void OnWaveChanged(int wave)
    {
        var previous = TypesFor(Math.Max(1, wave - 1));
        CurrentSettings = _waveTable.Get(wave);
        var added = TypesFor(wave).Where(name => !previous.Contains(name)).ToArray();
        var bannerText = IsWardenWave(wave) ? BannerNames["Warden"]
            : added.Length > 0 ? BannerNames.GetValueOrDefault(added[0], added[0].ToUpperInvariant())
            : string.Empty;
        _hud.ShowWaveBanner(bannerText.Length == 0 ? $"WAVE {wave}" : $"WAVE {wave} - {bannerText}");
        _bannerSecondsRemaining = 2.5d;
        _lastProgressPercent = -1;
        UpdateWaveHud();
        WaveChanged?.Invoke(CurrentSettings);
    }

    private void UpdateWaveHud()
    {
        var progressPercent = (int)Math.Floor(_clock.Progress * 100d);
        if (_lastProgressPercent == progressPercent)
        {
            return;
        }

        _lastProgressPercent = progressPercent;
        _hud.SetWave(CurrentWave, progressPercent);
    }
}
