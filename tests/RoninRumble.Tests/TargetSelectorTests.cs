using RoninRumble.Combos;
using RoninRumble.Gameplay.Core;
using Xunit;

namespace RoninRumble.Tests;

public sealed class TargetSelectorTests
{
    [Fact]
    public void AutoTargetingSkipsDecoysButTheirFirstKeyStillSelectsThem()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 1f, GameKey.A, IsDecoy: true),
            new TargetSelector.Candidate(2, 9f, GameKey.B)
        };

        Assert.Equal(2, TargetSelector.Select(candidates, null, null, false));
        Assert.Equal(1, TargetSelector.Select(candidates, 2, GameKey.A, false));
        Assert.Equal(2, TargetSelector.Select(candidates, 1, null, false));
    }

    [Fact]
    public void LockOnCyclesClockwiseAndWraps()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 1f, GameKey.A, Angle: 4f),
            new TargetSelector.Candidate(2, 1f, GameKey.B, Angle: 1f),
            new TargetSelector.Candidate(3, 1f, GameKey.C, Angle: 2.5f),
            new TargetSelector.Candidate(4, 1f, GameKey.D, IsDecoy: true, Angle: 3f),
            new TargetSelector.Candidate(5, 1f, GameKey.Up, IsActive: false, Angle: 3.5f)
        };

        Assert.Equal(2, TargetSelector.NextClockwise(candidates, null));
        Assert.Equal(3, TargetSelector.NextClockwise(candidates, 2));
        Assert.Equal(1, TargetSelector.NextClockwise(candidates, 3));
        Assert.Equal(2, TargetSelector.NextClockwise(candidates, 1));
    }

    [Fact]
    public void LockOnKeepsTheOnlyTarget()
    {
        var candidates = new[] { new TargetSelector.Candidate(7, 1f, GameKey.A, Angle: 2f) };

        Assert.Equal(7, TargetSelector.NextClockwise(candidates, 7));
        Assert.Null(TargetSelector.NextClockwise(System.Array.Empty<TargetSelector.Candidate>(), null));
    }

    [Fact]
    public void SelectsTheClosestActiveEnemyByDefault()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 25f, GameKey.A),
            new TargetSelector.Candidate(2, 4f, GameKey.B),
            new TargetSelector.Candidate(3, 9f, GameKey.C)
        };

        Assert.Equal(2, TargetSelector.Select(candidates, null, null, false));
    }

    [Fact]
    public void RetargetsToTheClosestEnemyWhoseFirstKeyMatches()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 1f, GameKey.A),
            new TargetSelector.Candidate(2, 16f, GameKey.B),
            new TargetSelector.Candidate(3, 4f, GameKey.B)
        };

        Assert.Equal(3, TargetSelector.Select(candidates, 1, GameKey.B, false));
    }

    [Fact]
    public void KeepsCurrentTargetWhenItsFirstKeyMatches()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 20f, GameKey.B),
            new TargetSelector.Candidate(2, 1f, GameKey.B)
        };

        Assert.Equal(1, TargetSelector.Select(candidates, 1, GameKey.B, false));
    }

    [Fact]
    public void KeepsLockedTargetEvenWhenAnotherFirstKeyMatches()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 20f, GameKey.A),
            new TargetSelector.Candidate(2, 1f, GameKey.B)
        };

        Assert.Equal(1, TargetSelector.Select(candidates, 1, GameKey.B, true));
    }

    [Fact]
    public void IgnoresInactiveCandidates()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 1f, GameKey.A, false),
            new TargetSelector.Candidate(2, 4f, GameKey.B)
        };

        Assert.Equal(2, TargetSelector.Select(candidates, 1, GameKey.A, false));
    }

    [Fact]
    public void FallsBackToClosestWhenCurrentTargetIsNoLongerActive()
    {
        var candidates = new[]
        {
            new TargetSelector.Candidate(1, 1f, GameKey.A, false),
            new TargetSelector.Candidate(2, 4f, GameKey.B),
            new TargetSelector.Candidate(3, 9f, GameKey.C)
        };

        Assert.Equal(2, TargetSelector.Select(candidates, 1, null, true));
    }
}