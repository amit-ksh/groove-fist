using System;
using System.Collections.Generic;
using System.Linq;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using RoninRumble.Ui;
using Godot;

namespace RoninRumble.Gameplay;

public partial class DifficultyDirector : Node
{
    private WaveClock _clock = null!;
    private WaveTable _waveTable = null!;
    private HudController _hud = null!;
    private double _bannerSecondsRemaining;
    private int _lastProgressPercent = -1;
    private string[][] _enemyTypes = Array.Empty<string[]>();
    private int _wardenEveryWaves;

    [Export] public DifficultyConfig Config { get; set; } = null!;

    public event Action<WaveSettings>? WaveChanged;

    public WaveSettings CurrentSettings { get; private set; }

    /// <summary>While held the wave clock stops (Practice, the tutorial, the start countdown). F2 still skips.</summary>
    public bool Held { get; set; }
    public int CurrentWave => _clock.CurrentWave;

    /// <summary>Enemy names the current wave may spawn; waves past the configured ones keep the last list.</summary>
    public bool IsWardenWave(int wave) => _wardenEveryWaves > 0 && wave % _wardenEveryWaves == 0;

    /// <summary>Enemy names the current wave may spawn; waves past the configured ones keep the last list.</summary>
    public IReadOnlyList<string> CurrentEnemyTypes => _enemyTypes[Math.Min(CurrentWave, _enemyTypes.Length) - 1];

    /// <summary>Every wave's enemy names, copied out of the resource once (no Godot collections at run time).</summary>
    public IReadOnlyList<IReadOnlyList<string>> AllEnemyTypes => _enemyTypes;
    public double WaveProgress => _clock.Progress;

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(Config);
        if (Config.Waves.Count == 0)
        {
            throw new InvalidOperationException("DifficultyConfig must contain at least one wave.");
        }

        var waveData = Config.Waves;
        var waves = new WaveSettings[waveData.Count];
        _enemyTypes = new string[waveData.Count][];
        _wardenEveryWaves = Config.WardenEveryWaves;
        for (var index = 0; index < waves.Length; index++)
        {
            var data = waveData[index] ?? throw new InvalidOperationException($"Difficulty wave {index + 1} is missing.");
            _enemyTypes[index] = data.EnemyTypes.ToArray();
            var unlocks = ComboUnlockParser.Parse(string.Join(",", data.Unlocks));
            waves[index] = new WaveSettings(
                data.Wave,
                data.BudgetMin,
                data.BudgetMax,
                data.MaxOnScreen,
                data.SpawnInterval,
                data.ApproachTime,
                unlocks,
                data.ModifierChance);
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
        var previousUnlocks = CurrentSettings.Unlocks;
        CurrentSettings = _waveTable.Get(wave);
        var newlyUnlocked = CurrentSettings.Unlocks & ~previousUnlocks;
        var bannerText = IsWardenWave(wave) ? "THE WARDEN APPROACHES" : GetUnlockBanner(newlyUnlocked);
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

    private static string GetUnlockBanner(ComboUnlocks unlocks)
    {
        if ((unlocks & ComboUnlocks.Chord) != 0)
        {
            return "CHORDS INCOMING";
        }

        if ((unlocks & ComboUnlocks.Hold) != 0)
        {
            return "HOLDS INCOMING";
        }

        if ((unlocks & ComboUnlocks.Mash) != 0)
        {
            return "MASHES INCOMING";
        }

        if ((unlocks & ComboUnlocks.Mirror) != 0)
        {
            return "MIRRORS AND DECOYS";
        }

        if ((unlocks & ComboUnlocks.Reverse) != 0)
        {
            return "REVERSALS INCOMING";
        }

        return string.Empty;
    }
}