using RoninRumble.Fx.Core;
using Xunit;

namespace RoninRumble.Tests;

public class RetroResolutionTests
{
    [Theory]
    [InlineData(720, 3)]
    [InlineData(1080, 4)]
    [InlineData(1440, 6)]
    [InlineData(768, 3)]
    [InlineData(479, 1)]
    [InlineData(100, 1)]
    public void PixelsAreWholeDevicePixelsWithAtLeast240Lines(int height, int expected)
    {
        var size = RetroResolution.PixelSize(height);
        Assert.Equal(expected, size);
        Assert.True(height / size >= RetroResolution.MinimumLines || size == 1);
    }
}
