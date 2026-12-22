using System;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public class EnemyMotionTests
{
    [Fact]
    public void PlainApproachCoversTheDistanceInTheScaledApproachTime()
    {
        var plan = ApproachPlan.Create(13f, 6f, 1f);

        Assert.Equal(13f / 6f, plan.CruiseSpeed, 4);
        Assert.Equal(plan.CruiseSpeed, plan.DashSpeed, 4);
        Assert.Equal(6f, plan.TotalSeconds(13f), 4);
        Assert.Equal(3.75f, ApproachPlan.Create(13f, 6f, 1.6f).TotalSeconds(13f), 4);
    }

    [Fact]
    public void DasherPausesPartWayAndDashesTheRest()
    {
        var plan = ApproachPlan.Create(10f, 5f, 1.6f, 0.6f, 0.5f, 2.5f);

        Assert.Equal(3.2f, plan.CruiseSpeed, 4);
        Assert.Equal(8f, plan.DashSpeed, 4);
        Assert.Equal(6f, plan.PauseAtDistance, 4);
        Assert.Equal(6f / 3.2f + 0.5f + 4f / 8f, plan.TotalSeconds(10f), 4);
    }

    [Theory]
    [InlineData(-1f, 5f, 1f, 0f, 0f, 1f)]
    [InlineData(10f, 0f, 1f, 0f, 0f, 1f)]
    [InlineData(10f, 5f, 0f, 0f, 0f, 1f)]
    [InlineData(10f, 5f, 1f, 1f, 0.5f, 1f)]
    [InlineData(10f, 5f, 1f, 0.5f, -1f, 1f)]
    [InlineData(10f, 5f, 1f, 0.5f, 0.5f, 0f)]
    public void RejectsInvalidPlans(float distance, float seconds, float speed, float at, float pause, float dash) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ApproachPlan.Create(distance, seconds, speed, at, pause, dash));

    [Fact]
    public void PickerFollowsTheWeights()
    {
        var weights = new[] { 5f, 0f, 2f, 1f };

        Assert.Equal(0, EnemyPicker.Pick(weights, 0d));
        Assert.Equal(0, EnemyPicker.Pick(weights, 0.62));
        Assert.Equal(2, EnemyPicker.Pick(weights, 0.63));
        Assert.Equal(2, EnemyPicker.Pick(weights, 0.87));
        Assert.Equal(3, EnemyPicker.Pick(weights, 0.88));
        Assert.Equal(3, EnemyPicker.Pick(weights, 1d));
    }

    [Fact]
    public void PickerRejectsUnusableWeights()
    {
        Assert.Throws<ArgumentException>(() => EnemyPicker.Pick(new[] { 0f, 0f }, 0.5));
        Assert.Throws<ArgumentOutOfRangeException>(() => EnemyPicker.Pick(new[] { 1f, -1f }, 0.5));
    }
}
