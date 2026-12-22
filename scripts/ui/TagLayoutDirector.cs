using Godot;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Ui;

/// <summary>
/// Runs the GDD 6 tag layout every frame: projects each enemy's tag to the screen, compacts all but the
/// four nearest, resolves overlaps with <see cref="TagLayout"/>, and moves tags in world space to match.
/// Displaced tags get a thin leader line back to their anchor. Uses fixed arrays: no per-frame allocation.
/// </summary>
public partial class TagLayoutDirector : Control
{
    private const int Capacity = 16;
    private const float LeaderMinimumPixels = 8f;
    private const float LeaderWidth = 2f;

    private static readonly Color LeaderColor = new(1f, 0.9f, 0.95f, 0.55f);

    private readonly TagLayout.Box[] _boxes = new TagLayout.Box[Capacity];
    private readonly int[] _order = new int[Capacity];
    private readonly EnemyController[] _enemies = new EnemyController[Capacity];
    private readonly float[] _pixelsPerMeter = new float[Capacity];
    private readonly Vector2[] _leaders = new Vector2[Capacity * 2];
    private int _leaderCount;
    private EnemySpawner _spawner = null!;
    private Node3D _player = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _spawner = GetNode<EnemySpawner>("%EnemySpawner");
        _player = GetNode<Node3D>("%Player");
    }

    public override void _Process(double delta)
    {
        var camera = GetViewport().GetCamera3D();
        if (camera is null)
        {
            return;
        }

        var count = 0;
        var active = _spawner.ActiveEnemies;
        for (var index = 0; index < active.Count && count < Capacity; index++)
        {
            var enemy = active[index];
            if (enemy.IsActive && !camera.IsPositionBehind(enemy.Tag.AnchorPosition))
            {
                _enemies[count] = enemy;
                _boxes[count] = new TagLayout.Box
                {
                    Distance = enemy.GlobalPosition.DistanceSquaredTo(_player.GlobalPosition),
                    Targeted = enemy.Tag.IsTargeted
                };
                count++;
            }
        }

        TagLayout.ChooseCompact(_boxes, count);
        var right = camera.GlobalBasis.X;
        var up = camera.GlobalBasis.Y;
        for (var index = 0; index < count; index++)
        {
            var tag = _enemies[index].Tag;
            tag.SetCompact(_boxes[index].Compact);
            var anchor = tag.AnchorPosition;
            var screen = camera.UnprojectPosition(anchor);
            var edge = camera.UnprojectPosition(anchor + right);
            var pixels = Mathf.Max(1f, Mathf.Abs(edge.X - screen.X));
            _pixelsPerMeter[index] = pixels;
            ref var box = ref _boxes[index];
            box.Width = tag.WorldWidth * pixels;
            box.Height = tag.WorldHeight * pixels;
            box.X = screen.X;
            // Stacked rows grow upward from the anchor, so the box centre sits above it.
            box.Y = screen.Y - (box.Height - pixels) * 0.5f;
        }

        var size = GetViewportRect().Size;
        TagLayout.Solve(_boxes, count, _order, size.X, size.Y);
        _leaderCount = 0;
        for (var index = 0; index < count; index++)
        {
            ref readonly var box = ref _boxes[index];
            var pixels = _pixelsPerMeter[index];
            _enemies[index].Tag.SetLayoutOffset(right * (box.OffsetX / pixels) - up * (box.OffsetY / pixels));
            if (Mathf.Abs(box.OffsetY) >= LeaderMinimumPixels || Mathf.Abs(box.OffsetX) >= LeaderMinimumPixels)
            {
                var anchor = new Vector2(box.X, box.Y + box.Height * 0.5f);
                _leaders[_leaderCount++] = anchor + new Vector2(box.OffsetX, box.OffsetY);
                _leaders[_leaderCount++] = anchor;
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        for (var index = 0; index + 1 < _leaderCount; index += 2)
        {
            DrawLine(_leaders[index], _leaders[index + 1], LeaderColor, LeaderWidth, true);
        }
    }
}
