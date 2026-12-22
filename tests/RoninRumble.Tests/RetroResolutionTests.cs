using RoninRumble.Fx.Core;
using Xunit;

namespace RoninRumble.Tests;

public class RetroResolutionTests
{
    [Theory]
    [InlineData(720, 2)]
    [InlineData(1080, 3)]
    [InlineData(1440, 4)]
    [InlineData(768, 2)]
    [InlineData(719, 1)]
    [InlineData(100, 1)]
    public void PixelsAreWholeDevicePixelsWithAtLeast360Lines(int height, int expected)
    {
        var size = RetroResolution.PixelSize(height);
        Assert.Equal(expected, size);
        Assert.True(height / size >= RetroResolution.MinimumLines || size == 1);
    }
}
