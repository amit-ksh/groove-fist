using Godot;
using RoninRumble.Inputs;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

public partial class HudController : Control
{
    private Label _livesLabel = null!;
    private Label _scoreLabel = null!;
    private Label _streakLabel = null!;
    private Label _waveLabel = null!;
    private ProgressBar _waveProgress = null!;
    private Label _waveBanner = null!;
    private Label _hintLabel = null!;
    private Label _judgmentLabel = null!;
    private Tween? _judgmentTween;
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
    private static readonly Color PerfectColor = new("ffd56b");
    private static readonly Color GreatColor = new("5ef2e0");
    private static readonly Color GoodColor = new("f4efe6");
    private static readonly Color MissColor = new("ff4d5e");

    public event System.Action<Vector2, bool>? HeartLost;

    public override void _Ready()
    {
        EnsureControls();
        _waveProgress.MaxValue = 100;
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
        _streakLabel.Text = $"×{ScoreCalculator.StreakMultiplier(state.Streak):0.0}  STREAK {state.Streak}";
    }

    public void SetWave(int wave, int progressPercent)
    {
        EnsureControls();
        _waveLabel.Text = $"WAVE {wave}";
        _waveProgress.Value = progressPercent;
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

    /// <summary>GDD 9.2: the judgement pops above the hero, then fades. A new one replaces the last at once.</summary>
    public void ShowJudgment(Judgment judgment)
    {
        EnsureControls();
        _judgmentLabel.Text = judgment.ToString().ToUpperInvariant();
        _judgmentLabel.AddThemeColorOverride("font_color", judgment switch
        {
            Judgment.Perfect => PerfectColor,
            Judgment.Great => GreatColor,
            Judgment.Good => GoodColor,
            _ => MissColor
        });
        _judgmentLabel.PivotOffset = _judgmentLabel.Size * 0.5f;
        _judgmentLabel.Scale = Vector2.One * (judgment == Judgment.Perfect ? 1.35f : 1.15f);
        _judgmentLabel.Modulate = Colors.White;
        _judgmentLabel.Show();
        _judgmentTween?.Kill();
        _judgmentTween = CreateTween();
        _judgmentTween.TweenProperty(_judgmentLabel, "scale", Vector2.One, 0.12).SetTrans(Tween.TransitionType.Back);
        _judgmentTween.TweenInterval(0.25);
        _judgmentTween.TweenProperty(_judgmentLabel, "modulate", new Color(1f, 1f, 1f, 0f), 0.25);
    }

    public string JudgmentText => _judgmentLabel?.Text ?? string.Empty;

    /// <summary>Tutorial instructions and one-off hints, below the wave banner and clear of the hero's ring.</summary>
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

    public void ShowWaveBanner(string text)
    {
        EnsureControls();
        _waveBanner.Text = text;
        _waveBanner.Show();
    }

    public void HideWaveBanner()
    {
        EnsureControls();
        _waveBanner.Hide();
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
        _waveLabel = GetNode<Label>("%WaveLabel");
        _waveProgress = GetNode<ProgressBar>("%WaveProgress");
        _waveBanner = GetNode<Label>("%WaveBanner");
        _hintLabel = GetNode<Label>("%HintLabel");
        _glyphs = GetNode<DeviceGlyphService>("/root/DeviceGlyphs");
        _overdriveBar = GetNode<ProgressBar>("%OverdriveBar");
        _overdriveLabel = GetNode<Label>("%OverdriveLabel");
        _overdriveFill = (StyleBoxFlat)_overdriveBar.GetThemeStylebox("fill").Duplicate();
        _overdriveBar.AddThemeStyleboxOverride("fill", _overdriveFill);
        _overdriveBar.MaxValue = 100;
        _waveProgress.MaxValue = 100;
        _judgmentLabel = UiStyle.CreateLabel(string.Empty, 44, Colors.White, HorizontalAlignment.Center);
        _judgmentLabel.Name = "JudgmentLabel";
        _judgmentLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        _judgmentLabel.AddThemeConstantOverride("outline_size", 10);
        _judgmentLabel.AddThemeColorOverride("font_outline_color", new Color(0.06f, 0.04f, 0.08f, 0.9f));
        _judgmentLabel.SetAnchorsPreset(LayoutPreset.CenterTop);
        _judgmentLabel.AnchorTop = _judgmentLabel.AnchorBottom = 0.3f;
        _judgmentLabel.OffsetLeft = -200;
        _judgmentLabel.OffsetRight = 200;
        _judgmentLabel.MouseFilter = MouseFilterEnum.Ignore;
        _judgmentLabel.Hide();
        AddChild(_judgmentLabel);
    }
}