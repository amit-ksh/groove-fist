using System;
using System.Collections.Generic;
using System.Linq;
using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;
using PulseRonin.Ui;
using Godot;

namespace PulseRonin.Gameplay;

public partial class DifficultyDirector : Node
{
    private TierClock _clock = null!;
    private TierTable _tierTable = null!;
    private HudController _hud = null!;
    private double _bannerSecondsRemaining;
    private int _lastProgressPercent = -1;
    private string[][] _enemyTypes = Array.Empty<string[]>();
    private int _wardenEveryTiers;

    [Export] public DifficultyConfig Config { get; set; } = null!;

    public event Action<TierSettings>? TierChanged;

    public TierSettings CurrentSettings { get; private set; }

    /// <summary>While held the tier clock stops (Practice, the tutorial, the start countdown). F2 still skips.</summary>
    public bool Held { get; set; }
    public int CurrentTier => _clock.CurrentTier;

    /// <summary>Enemy names the current tier may spawn; tiers past the configured ones keep the last list.</summary>
    public bool IsWardenTier(int tier) => _wardenEveryTiers > 0 && tier % _wardenEveryTiers == 0;

    /// <summary>Enemy names the current tier may spawn; tiers past the configured ones keep the last list.</summary>
    public IReadOnlyList<string> CurrentEnemyTypes => _enemyTypes[Math.Min(CurrentTier, _enemyTypes.Length) - 1];

    /// <summary>Every tier's enemy names, copied out of the resource once (no Godot collections at run time).</summary>
    public IReadOnlyList<IReadOnlyList<string>> AllEnemyTypes => _enemyTypes;
    public double TierProgress => _clock.Progress;

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(Config);
        if (Config.Tiers.Count == 0)
        {
            throw new InvalidOperationException("DifficultyConfig must contain at least one tier.");
        }

        var tierData = Config.Tiers;
        var tiers = new TierSettings[tierData.Count];
        _enemyTypes = new string[tierData.Count][];
        _wardenEveryTiers = Config.WardenEveryTiers;
        for (var index = 0; index < tiers.Length; index++)
        {
            var data = tierData[index] ?? throw new InvalidOperationException($"Difficulty tier {index + 1} is missing.");
            _enemyTypes[index] = data.EnemyTypes.ToArray();
            var unlocks = ComboUnlockParser.Parse(string.Join(",", data.Unlocks));
            tiers[index] = new TierSettings(
                data.Tier,
                data.BudgetMin,
                data.BudgetMax,
                data.MaxOnScreen,
                data.SpawnInterval,
                data.ApproachTime,
                unlocks,
                data.ModifierChance);
        }

        _tierTable = new TierTable(tiers);
        var setup = GetNode<PulseRonin.Core.GameState>("/root/GameState").Setup;
        _clock = new TierClock(TierClock.DefaultTierDurationSeconds, setup.StartTier);
        Held = setup.HoldsTier;
        _clock.TierChanged += OnTierChanged;
        _hud = GetNode<HudController>("%Hud");
        CurrentSettings = _tierTable.Get(_clock.CurrentTier);
        UpdateTierHud();
    }

    public override void _Process(double delta)
    {
        if (!Held)
        {
            _clock.Advance(delta);
        }

        UpdateTierHud();

        if (_bannerSecondsRemaining > 0d)
        {
            _bannerSecondsRemaining -= delta;
            if (_bannerSecondsRemaining <= 0d)
            {
                _hud.HideTierBanner();
            }
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
#if DEBUG
        if (inputEvent is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F2 })
        {
            _clock.SkipTier();
            GetViewport().SetInputAsHandled();
        }
#endif
    }

    private void OnTierChanged(int tier)
    {
        var previousUnlocks = CurrentSettings.Unlocks;
        CurrentSettings = _tierTable.Get(tier);
        var newlyUnlocked = CurrentSettings.Unlocks & ~previousUnlocks;
        var bannerText = IsWardenTier(tier) ? "THE WARDEN APPROACHES" : GetUnlockBanner(newlyUnlocked);
        _hud.ShowTierBanner(bannerText.Length == 0 ? $"TIER {tier}" : $"TIER {tier} - {bannerText}");
        _bannerSecondsRemaining = 2.5d;
        _lastProgressPercent = -1;
        UpdateTierHud();
        TierChanged?.Invoke(CurrentSettings);
    }

    private void UpdateTierHud()
    {
        var progressPercent = (int)Math.Floor(_clock.Progress * 100d);
        if (_lastProgressPercent == progressPercent)
        {
            return;
        }

        _lastProgressPercent = progressPercent;
        _hud.SetTier(CurrentTier, progressPercent);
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