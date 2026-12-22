using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public class TagLayoutTests
{
    private const float Width = 1280f;
    private const float Height = 720f;

    [Fact]
    public void SeparateTagsStayOnTheirAnchors()
    {
        var boxes = new[] { Box(300, 300, 1), Box(800, 300, 2) };
        TagLayout.Solve(boxes, 2, new int[2], Width, Height);

        Assert.All(boxes, box => Assert.Equal(0f, box.OffsetY));
        Assert.All(boxes, box => Assert.Equal(0f, box.OffsetX));
    }

    [Fact]
    public void OverlappingTagsArePushedApartWithinTheLimit()
    {
        var boxes = new[] { Box(600, 300, 1), Box(620, 310, 2) };
        TagLayout.Solve(boxes, 2, new int[2], Width, Height);

        Assert.Equal(0f, boxes[0].OffsetY);
        Assert.InRange(System.MathF.Abs(boxes[1].OffsetY), 1f, TagLayout.MaxShift);
        var gap = System.MathF.Abs(boxes[1].Y + boxes[1].OffsetY - boxes[0].Y);
        Assert.True(gap >= 30f, $"Tags still overlap (gap {gap}).");
    }

    [Fact]
    public void TheTargetedTagNeverMovesEvenWhenFarther()
    {
        var boxes = new[] { Box(600, 300, 1), Box(610, 305, 5, targeted: true) };
        TagLayout.Solve(boxes, 2, new int[2], Width, Height);

        Assert.Equal(0f, boxes[1].OffsetY);
        Assert.NotEqual(0f, boxes[0].OffsetY);
    }

    [Fact]
    public void ShiftsNeverExceedTheLimitWhenCrowded()
    {
        var boxes = new TagLayout.Box[8];
        for (var index = 0; index < boxes.Length; index++)
        {
            boxes[index] = Box(640, 360, index + 1);
        }

        TagLayout.Solve(boxes, 8, new int[8], Width, Height);

        Assert.All(boxes, box => Assert.InRange(box.OffsetY, -TagLayout.MaxShift, TagLayout.MaxShift));
    }

    [Fact]
    public void TagsStayInsideTheScreenMargin()
    {
        var boxes = new[] { Box(10, 5, 1), Box(1275, 715, 2) };
        TagLayout.Solve(boxes, 2, new int[2], Width, Height);

        Assert.Equal(TagLayout.ScreenMargin + 50f, boxes[0].X + boxes[0].OffsetX);
        Assert.Equal(TagLayout.ScreenMargin + 15f, boxes[0].Y + boxes[0].OffsetY);
        Assert.Equal(Width - TagLayout.ScreenMargin - 50f, boxes[1].X + boxes[1].OffsetX);
    }

    [Fact]
    public void OnlyTheFourNearestAndTheTargetShowFullTags()
    {
        var boxes = new TagLayout.Box[7];
        for (var index = 0; index < boxes.Length; index++)
        {
            boxes[index] = Box(100 * index, 300, 10 - index);
        }

        boxes[0].Targeted = true;
        TagLayout.ChooseCompact(boxes, boxes.Length);

        Assert.False(boxes[0].Compact);
        Assert.Equal(new[] { false, true, true, false, false, false, false }, System.Array.ConvertAll(boxes, box => box.Compact));
    }

    private static TagLayout.Box Box(float x, float y, float distance, bool targeted = false) =>
        new() { X = x, Y = y, Width = 100, Height = 30, Distance = distance, Targeted = targeted };
}
