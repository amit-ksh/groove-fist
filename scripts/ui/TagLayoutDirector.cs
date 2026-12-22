using Godot;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

/// <summary>
/// Keeps the one visible combo tag, the targeted enemy's, inside the screen margin (<see cref="TagLayout"/>).
/// A tag pushed off its anchor gets a thin leader line back to the enemy.
/// </summary>
public partial class TagLayoutDirector : Control
{
    private const float LeaderMinimumPixels = 8f;
    private const float LeaderWidth = 2f;

    private static readonly Color LeaderColor = new(1f, 0.9f, 0.95f, 0.55f);

    private EnemySpawner _spawner = null!;
    private Vector2 _leaderFrom;
    private Vector2 _leaderTo;
    private bool _hasLeader;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
    }

    public override void _Process(double delta)
    {
        var hadLeader = _hasLeader;
        _hasLeader = false;
        var camera = GetViewport().GetCamera3D();
        var target = camera is null ? null : FindTarget(camera);
        if (target is not null && camera is not null)
        {
            var tag = target.Tag;
            var anchor = tag.AnchorPosition;
            var screen = camera.UnprojectPosition(anchor);
            var pixels = Mathf.Max(1f, Mathf.Abs(camera.UnprojectPosition(anchor + camera.GlobalBasis.X).X - screen.X));
            var width = tag.WorldWidth * pixels;
            var height = tag.WorldHeight * pixels;
            // Stacked rows grow upward from the anchor, so the box centre sits above it.
            var centreY = screen.Y - (height - pixels) * 0.5f;
            var size = GetViewportRect().Size;
            var (shiftX, shiftY) = TagLayout.KeepOnScreen(screen.X, centreY, width, height, size.X, size.Y);
            tag.SetLayoutOffset(camera.GlobalBasis.X * (shiftX / pixels) - camera.GlobalBasis.Y * (shiftY / pixels));
            if (Mathf.Abs(shiftX) >= LeaderMinimumPixels || Mathf.Abs(shiftY) >= LeaderMinimumPixels)
            {
                _leaderTo = new Vector2(screen.X, centreY + height * 0.5f);
                _leaderFrom = _leaderTo + new Vector2(shiftX, shiftY);
                _hasLeader = true;
            }
        }

        if (_hasLeader || hadLeader)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_hasLeader)
        {
            DrawLine(_leaderFrom, _leaderTo, LeaderColor, LeaderWidth, true);
        }
    }

    private EnemyController? FindTarget(Camera3D camera)
    {
        foreach (var enemy in _spawner.ActiveEnemies)
        {
            if (enemy.IsActive && enemy.Tag.IsTargeted && !camera.IsPositionBehind(enemy.Tag.AnchorPosition))
            {
                return enemy;
            }
        }

        return null;
    }
}
