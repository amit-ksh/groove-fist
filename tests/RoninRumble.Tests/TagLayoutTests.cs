using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public class TagLayoutTests
{
    [Fact]
    public void ATagThatFitsStaysOnItsAnchor()
    {
        Assert.Equal((0f, 0f), TagLayout.KeepOnScreen(640, 360, 200, 60, 1280, 720));
    }

    [Theory]
    [InlineData(10, 360, 114, 0)]
    [InlineData(1275, 360, -119, 0)]
    [InlineData(640, 5, 0, 44)]
    [InlineData(640, 715, 0, -44)]
    public void TagsNearAnEdgeSlideBackInsideTheMargin(float x, float y, float shiftX, float shiftY)
    {
        var (dx, dy) = TagLayout.KeepOnScreen(x, y, 200, 50, 1280, 720);
        Assert.Equal(shiftX, dx, 3);
        Assert.Equal(shiftY, dy, 3);
    }

    [Fact]
    public void ATagWiderThanTheScreenIsCentred()
    {
        var (dx, _) = TagLayout.KeepOnScreen(100, 360, 1400, 50, 1280, 720);
        Assert.Equal(540f, dx, 3);
    }
}
