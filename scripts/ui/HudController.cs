using Godot;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Ui;

public partial class HudController : Control
{
    private Label _livesLabel = null!;
    private Label _scoreLabel = null!;
    private Label _streakLabel = null!;
    private Label _tierLabel = null!;
    private ProgressBar _tierProgress = null!;
    private Label _tierBanner = null!;
    private int _displayedLives;

    public event System.Action<Vector2, bool>? HeartLost;

    public override void _Ready()
    {
        EnsureControls();
        _tierProgress.MaxValue = 100;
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

    public void SetTier(int tier, int progressPercent)
    {
        EnsureControls();
        _tierLabel.Text = $"TIER {tier}";
        _tierProgress.Value = progressPercent;
    }

    public void ShowTierBanner(string text)
    {
        EnsureControls();
        _tierBanner.Text = text;
        _tierBanner.Show();
    }

    public void HideTierBanner()
    {
        EnsureControls();
        _tierBanner.Hide();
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
        _tierLabel = GetNode<Label>("%TierLabel");
        _tierProgress = GetNode<ProgressBar>("%TierProgress");
        _tierBanner = GetNode<Label>("%TierBanner");
        _tierProgress.MaxValue = 100;
    }
}