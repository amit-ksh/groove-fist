using System;
using System.Collections.Generic;
using System.Linq;
using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using RoninRumble.Ui;
using Godot;

namespace RoninRumble.Gameplay;

/// <summary>
/// GDD 7: runs the difficulty curve on game time. There are no waves: settings rise smoothly with the run clock up to
/// the ceiling, new combo kinds and enemy types arrive as stages are reached, and the Warden walks in on a timer.
/// </summary>
public partial class DifficultyDirector : Node
{
    private DifficultyCurve _curve = null!;
    private HudController _hud = null!;
    private double _bannerSecondsRemaining;
    private int _shownSecond = -1;
    private int _shownPercent = -1;
    private double _wardenEverySeconds;
    private double _nextWardenAt;

    [Export] public DifficultyConfig Config { get; set; } = null!;

    /// <summary>A new stage was reached: new combo kinds or enemy types may now appear.</summary>
    public event Action<int>? StageReached;

    /// <summary>Time for the Warden to walk in.</summary>
    public event Action? WardenDue;

    /// <summary>While held the clock stops (Practice, the tutorial, the start countdown). F2 still skips.</summary>
    public bool Held { get; set; }

    /// <summary>Run time on the difficulty clock, in seconds.</summary>
    public double Elapsed { get; private set; }

    public int CurrentStage { get; private set; }
    public DifficultySettings CurrentSettings { get; private set; }

    /// <summary>0 at the start, 1 once the ceiling is reached.</summary>
    public double Intensity => _curve.Intensity(Elapsed);

    /// <summary>Enemy names the current stage may spawn.</summary>
    public IReadOnlyList<string> CurrentEnemyTypes => _curve.Stages[CurrentStage].EnemyTypes;

    /// <summary>Every stage's enemy names.</summary>
    public IEnumerable<IReadOnlyList<string>> AllEnemyTypes => _curve.Stages.Select(stage => stage.EnemyTypes);

    public override void _Ready()
    {
        ArgumentNullException.ThrowIfNull(Config);
        _curve = BuildCurve(Config);
        _wardenEverySeconds = Config.WardenEverySeconds;
        var setup = GetNode<RoninRumble.Core.GameState>("/root/GameState").Setup;
        Elapsed = setup.StartSeconds;
        Held = setup.HoldsClock;
        // Practice that starts on a Warden time meets the Warden at once.
        _nextWardenAt = Elapsed <= 0d ? _wardenEverySeconds : Math.Ceiling(Elapsed / _wardenEverySeconds) * _wardenEverySeconds;
        CurrentStage = _curve.StageAt(Elapsed);
        CurrentSettings = _curve.Sample(Elapsed);
        _hud = GetNode<HudController>("%Hud");
        UpdateHud();
    }

    /// <summary>The curve a config describes; also used by the Practice panel to describe a start time.</summary>
    public static DifficultyCurve BuildCurve(DifficultyConfig config)
    {
        var stages = new List<DifficultyStage>();
        foreach (var data in config.Stages)
        {
            ArgumentNullException.ThrowIfNull(data);
            var unlocks = ComboUnlockParser.Parse(string.Join(",", data.Unlocks));
            var settings = new DifficultySettings(data.BudgetMin, data.BudgetMax, data.Population, data.RespawnDelay,
                data.ApproachTime, unlocks, data.ModifierChance);
            stages.Add(new DifficultyStage(data.AtSeconds, settings, data.EnemyTypes.ToArray()));
        }

        return new DifficultyCurve(stages);
    }

    public override void _Process(double delta)
    {
        // Held, the clock stays put, but a Warden due at the start time (Practice) still arrives.
        Advance(Held ? Elapsed : Elapsed + delta);
        UpdateHud();
        if (_bannerSecondsRemaining > 0d && (_bannerSecondsRemaining -= delta) <= 0d)
        {
            _hud.HideBanner();
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
#if DEBUG
        if (inputEvent is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F2 } &&
            CurrentStage + 1 < _curve.Stages.Count)
        {
            Advance(_curve.Stages[CurrentStage + 1].AtSeconds);
            GetViewport().SetInputAsHandled();
        }
#endif
    }

    private void Advance(double seconds)
    {
        Elapsed = seconds;
        CurrentSettings = _curve.Sample(Elapsed);
        var stage = _curve.StageAt(Elapsed);
        while (CurrentStage < stage)
        {
            var previousUnlocks = _curve.Stages[CurrentStage].Settings.Unlocks;
            CurrentStage++;
            var banner = GetUnlockBanner(_curve.Stages[CurrentStage].Settings.Unlocks & ~previousUnlocks);
            if (banner.Length > 0)
            {
                ShowBanner(banner);
            }

            StageReached?.Invoke(CurrentStage);
        }

        if (_wardenEverySeconds > 0d && Elapsed >= _nextWardenAt)
        {
            _nextWardenAt += _wardenEverySeconds;
            ShowBanner("THE WARDEN APPROACHES");
            WardenDue?.Invoke();
        }
    }

    private void ShowBanner(string text)
    {
        _hud.ShowBanner(text);
        _bannerSecondsRemaining = 2.5d;
    }

    private void UpdateHud()
    {
        var second = (int)Elapsed;
        var percent = (int)Math.Floor(Intensity * 100d);
        if (second == _shownSecond && percent == _shownPercent)
        {
            return;
        }

        _shownSecond = second;
        _shownPercent = percent;
        _hud.SetClock(Elapsed, Intensity);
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
