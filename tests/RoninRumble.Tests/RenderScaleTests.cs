using RoninRumble.Fx.Core;
using Xunit;

namespace RoninRumble.Tests;

public class RenderScaleTests
{
    [Theory]
    [InlineData(720, 1f)]
    [InlineData(719, 1f)]
    [InlineData(1080, 0.67f)]
    [InlineData(1440, 0.5f)]
    public void LargeWindowsRenderAboutSevenHundredTwentyLines(int height, float expected)
    {
        Assert.Equal(expected, RenderScale.For(height), 3);
    }
}
