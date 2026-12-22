using PulseRonin.Gameplay.Core;
using Xunit;

namespace PulseRonin.Tests;

public sealed class HitStopWindowTests
{
    [Fact]
    public void ShortSlashRestoresPreviousSpeedOnceAfterFortyRealMilliseconds()
    {
        var window = new HitStopWindow();
        window.Start(10_000, 1, 0.8);
        Assert.Null(window.Expire(49_999));
        Assert.Equal(0.8, window.Expire(50_000));
        Assert.Null(window.Cancel());
    }

    [Fact]
    public void LongerCombosAndOverlapsExtendButCapTheSameWindow()
    {
        var window = new HitStopWindow();
        window.Start(0, 5, 1);
        Assert.Null(window.Expire(41_000));
        window.Start(42_000, 6, 0.05);
        Assert.Null(window.Expire(70_000));
        Assert.Equal(1d, window.Expire(80_000));
    }

    [Fact]
    public void PauseCancelsTheDeadlineWithoutAffectingTheNextSlash()
    {
        var window = new HitStopWindow();
        window.Start(0, 2, 1);
        Assert.Equal(1d, window.Cancel());
        window.Start(90_000, 1, 0.7);
        Assert.Null(window.Expire(100_000));
        Assert.Equal(0.7, window.Cancel());
    }
}