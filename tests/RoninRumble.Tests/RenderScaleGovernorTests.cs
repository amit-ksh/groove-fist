using RoninRumble.Fx.Core;
using Xunit;

namespace RoninRumble.Tests;

public class RenderScaleGovernorTests
{
    private const double Frame = 1d / 60d;

    [Fact]
    public void StaysNativeWhileWithinBudget()
    {
        var governor = new RenderScaleGovernor();
        Assert.False(Run(governor, 14d, 5));
        Assert.Equal(1f, governor.Scale);
    }

    [Fact]
    public void LowersOneStepPerSlowWindowDownToTheMinimum()
    {
        var governor = new RenderScaleGovernor();
        Assert.True(Run(governor, 25d, 1));
        Assert.Equal(0.9f, governor.Scale);
        Run(governor, 25d, 10);
        Assert.Equal(RenderScaleGovernor.MinScale, governor.Scale);
    }

    [Fact]
    public void RaisesOnlyAfterSeveralFastWindows()
    {
        var governor = new RenderScaleGovernor();
        Run(governor, 25d, 2);
        Assert.Equal(0.8f, governor.Scale);
        Run(governor, 8d, RenderScaleGovernor.FastWindowsToRaise - 1);
        Assert.Equal(0.8f, governor.Scale);
        Run(governor, 8d, 1);
        Assert.Equal(0.9f, governor.Scale);
    }

    [Fact]
    public void FrameTimesBetweenTheThresholdsHoldTheScale()
    {
        var governor = new RenderScaleGovernor();
        Run(governor, 25d, 1);
        Run(governor, 8d, 2);
        Run(governor, 13d, 1);
        Run(governor, 8d, 2);
        Assert.Equal(0.9f, governor.Scale);
    }

    [Fact]
    public void IgnoresInvalidSamples()
    {
        var governor = new RenderScaleGovernor();
        Assert.False(governor.Sample(double.NaN, Frame));
        Assert.False(governor.Sample(0d, Frame));
        Assert.False(governor.Sample(20d, -1d));
        Assert.Equal(1f, governor.Scale);
    }

    private static bool Run(RenderScaleGovernor governor, double gpuMs, int windows)
    {
        var changed = false;
        for (var frame = 0; frame < windows * 60 + 1; frame++)
        {
            changed |= governor.Sample(gpuMs, Frame);
        }

        return changed;
    }
}
