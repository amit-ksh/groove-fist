using System;
using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;
using Godot;

namespace PulseRonin.Gameplay;

public partial class DifficultyDirector : Node
{
    private TierClock _clock = null!;
    private TierTable _tierTable = null!;
    private Label _tierLabel = null!;
    private Label _tierBanner = null!;
    private double _bannerSecondsRemaining;
    private int _lastProgressPercent = -1;

    [Export] public DifficultyConfig Config { get; set; } = null!;

    public event Action<TierSettings>? TierChanged;

    public TierSettings CurrentSettings { get; private set; }
    public int CurrentTier => _clock.CurrentTier;

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(Config);
        if (Config.Tiers.Count == 0)
        {
            throw new InvalidOperationException("DifficultyConfig must contain at least one tier.");
        }

        var tiers = new TierSettings[Config.Tiers.Count];
        for (var index = 0; index < tiers.Length; index++)
        {
            var data = Config.Tiers[index] ?? throw new InvalidOperationException($"Difficulty tier {index + 1} is missing.");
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
        _clock = new TierClock();
        _clock.TierChanged += OnTierChanged;
        _tierLabel = GetNode<Label>("%TierLabel");
        _tierBanner = GetNode<Label>("%TierBanner");
        CurrentSettings = _tierTable.Get(1);
        UpdateTierLabel();
    }

    public override void _Process(double delta)
    {
        _clock.Advance(delta);
        UpdateTierLabel();

        if (_bannerSecondsRemaining > 0d)
        {
            _bannerSecondsRemaining -= delta;
            if (_bannerSecondsRemaining <= 0d)
            {
                _tierBanner.Hide();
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
        var bannerText = GetUnlockBanner(newlyUnlocked);
        _tierBanner.Text = bannerText.Length == 0 ? $"TIER {tier}" : $"TIER {tier} - {bannerText}";
        _tierBanner.Show();
        _bannerSecondsRemaining = 2.5d;
        _lastProgressPercent = -1;
        UpdateTierLabel();
        TierChanged?.Invoke(CurrentSettings);
    }

    private void UpdateTierLabel()
    {
        var progressPercent = (int)Math.Floor(_clock.Progress * 100d);
        if (_lastProgressPercent == progressPercent)
        {
            return;
        }

        _lastProgressPercent = progressPercent;
        _tierLabel.Text = $"TIER {CurrentTier}  {progressPercent}%";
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

        return string.Empty;
    }
}