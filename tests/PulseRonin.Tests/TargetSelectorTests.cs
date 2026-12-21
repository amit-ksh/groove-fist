using PulseRonin.Combos;
using PulseRonin.Gameplay.Core;
using Xunit;

namespace PulseRonin.Tests;

public sealed class TargetSelectorTests
{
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