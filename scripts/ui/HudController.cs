using Godot;
using RoninRumble.Inputs;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

public partial class HudController : Control
{
    private Label _livesLabel = null!;
    private Label _scoreLabel = null!;
    private Label _streakLabel = null!;
    private Label _clockLabel = null!;
    private ProgressBar _speedBar = null!;
    private Label _banner = null!;
    private Label _hintLabel = null!;
    private DeviceGlyphService _glyphs = null!;
    private ProgressBar _overdriveBar = null!;
    private Label _overdriveLabel = null!;
    private StyleBoxFlat _overdriveFill = null!;
    private Tween? _overdrivePulse;
    private bool _overdriveFull;
    private int _displayedLives;

    private static readonly Color OverdriveCharging = new("1fd1b2");
    private static readonly Color OverdriveReady = new("ffd6ef");
    private static readonly Color OverdriveActive = new("ff2a4d");
    private static readonly Color OverdriveLabel = new(0.85f, 0.95f, 0.93f);
    private static readonly Color PulseDim = new(1f, 1f, 1f, 0.65f);

    public event System.Action<Vector2, bool>? HeartLost;

    public override void _Ready()
    {
        EnsureControls();
    }

    public void UpdateRunState(RunState state)
    {
        EnsureControls();
        if (state.Lives < _displayedLives)
        {
            var heart = _livesLabel.GetCharacterBounds(_livesLabel.Text.Length - 1);
            HeartLost?.Invoke(_livesLabel.GlobalPosition + heart.GetCenter(), state.IsGameOver);
        }
        _displayedLives = state.Lives;
        var lives = state.Lives == 0 ? "0" : string.Join(" ", new string('♥', state.Lives).ToCharArray());
        _livesLabel.Text = $"LIVES  {lives}";
        _scoreLabel.Text = $"{state.Score:N0}";
        var multiplier = System.Math.Min(1d + 0.1d * state.CleanKills, ScoreCalculator.MaximumStreakMultiplier);
        _streakLabel.Text = $"×{multiplier:0.0}  STREAK {state.CleanKills}";
    }

    /// <summary>Run time, and the speed bar filling toward the ceiling (GDD 7); at the ceiling it reads MAX.</summary>
    public void SetClock(double seconds, double intensity)
    {
        EnsureControls();
        var time = RunClock.Format(seconds);
        _clockLabel.Text = intensity >= 1d ? $"{time}  MAX" : time;
        _speedBar.Value = intensity * 100d;
    }

    /// <summary>Charging fills teal; full pulses with the key prompt; while active the bar drains in crimson.</summary>
    public void SetOverdrive(double fraction, bool full, bool active)
    {
        EnsureControls();
        _overdriveBar.Value = fraction * 100d;
        _overdriveFill.BgColor = active ? OverdriveActive : full ? OverdriveReady : OverdriveCharging;
        _overdriveLabel.Text = active ? "OVERDRIVE ×2" : full ? $"{_glyphs.LabelFor("overdrive")}  ▶  OVERDRIVE" : "OVERDRIVE";
        _overdriveLabel.AddThemeColorOverride("font_color", active ? OverdriveActive : full ? Colors.White : OverdriveLabel);
        var pulse = full && !active;
        if (pulse == _overdriveFull)
        {
            return;
        }

        _overdriveFull = pulse;
        _overdrivePulse?.Kill();
        _overdriveBar.Modulate = _overdriveLabel.Modulate = Colors.White;
        if (pulse)
        {
            _overdrivePulse = CreateTween().SetLoops();
            _overdrivePulse.TweenProperty(_overdriveBar, "modulate", PulseDim, 0.35).SetTrans(Tween.TransitionType.Sine);
            _overdrivePulse.TweenProperty(_overdriveBar, "modulate", Colors.White, 0.35).SetTrans(Tween.TransitionType.Sine);
        }
    }

    /// <summary>Tutorial instructions and one-off hints, below the banner and clear of the hero's ring.</summary>
    public void ShowHint(string text)
    {
        EnsureControls();
        _hintLabel.Text = text;
        _hintLabel.Show();
    }

    public void HideHint()
    {
        EnsureControls();
        _hintLabel.Hide();
    }

    public void ShowBanner(string text)
    {
        EnsureControls();
        _banner.Text = text;
        _banner.Show();
    }

    public void HideBanner()
    {
        EnsureControls();
        _banner.Hide();
    }

    private void EnsureControls()
    {
        if (_livesLabel is not null)
        {
            return;
        }

        _livesLabel = GetNode<Label>("%LivesLabel");
        _scoreLabel = GetNode<Label>("%ScoreLabel");
        _streakLabel = GetNode<Label>("%StreakLabel");
        _clockLabel = GetNode<Label>("%ClockLabel");
        _speedBar = GetNode<ProgressBar>("%SpeedBar");
        _banner = GetNode<Label>("%Banner");
        _hintLabel = GetNode<Label>("%HintLabel");
        _glyphs = GetNode<DeviceGlyphService>("/root/DeviceGlyphs");
        _overdriveBar = GetNode<ProgressBar>("%OverdriveBar");
        _overdriveLabel = GetNode<Label>("%OverdriveLabel");
        _overdriveFill = (StyleBoxFlat)_overdriveBar.GetThemeStylebox("fill").Duplicate();
        _overdriveBar.AddThemeStyleboxOverride("fill", _overdriveFill);
        _overdriveBar.MaxValue = 100;
        _speedBar.MaxValue = 100;
    }
}