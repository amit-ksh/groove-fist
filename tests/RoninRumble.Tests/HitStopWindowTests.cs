using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class HitStopWindowTests
{
    [Fact]
    public void ShortSlashEndsOnceAfterFortyRealMilliseconds()
    {
        var window = new HitStopWindow();
        window.Start(10_000, 1);
        Assert.False(window.Expire(49_999));
        Assert.True(window.Expire(50_000));
        Assert.False(window.Active);
        Assert.False(window.Cancel());
    }

    [Fact]
    public void LongerCombosAndOverlapsExtendButCapTheSameWindow()
    {
        var window = new HitStopWindow();
        window.Start(0, 5);
        Assert.False(window.Expire(41_000));
        window.Start(42_000, 6);
        Assert.False(window.Expire(70_000));
        Assert.True(window.Expire(80_000));
    }

    [Fact]
    public void PauseCancelsTheDeadlineWithoutAffectingTheNextSlash()
    {
        var window = new HitStopWindow();
        window.Start(0, 2);
        Assert.True(window.Cancel());
        window.Start(90_000, 1);
        Assert.False(window.Expire(100_000));
        Assert.True(window.Cancel());
    }
}
