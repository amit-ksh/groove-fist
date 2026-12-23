using GrooveFist.Fx.Core;
using Xunit;

namespace GrooveFist.Tests;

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
