using System;
using System.Collections.Generic;
using PulseRonin.Combos;

namespace PulseRonin.Gameplay.Core;

public static class TargetSelector
{
    public readonly record struct Candidate(int Id, float DistanceSquared, GameKey FirstKey, bool IsActive = true);

    public static int? Select(
        IReadOnlyList<Candidate> candidates,
        int? currentTargetId,
        GameKey? firstPressedKey,
        bool isLocked)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        Candidate? current = null;
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (candidate.IsActive && candidate.Id == currentTargetId)
            {
                current = candidate;
                break;
            }
        }

        if (current is { } activeCurrent &&
            (isLocked || firstPressedKey is { } key && activeCurrent.FirstKey == key))
        {
            return activeCurrent.Id;
        }

        if (firstPressedKey is { } pressedKey && FindClosest(candidates, pressedKey) is { } matching)
        {
            return matching.Id;
        }

        return FindClosest(candidates, null)?.Id;
    }

    private static Candidate? FindClosest(IReadOnlyList<Candidate> candidates, GameKey? firstKey)
    {
        Candidate? closest = null;
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (!candidate.IsActive ||
                firstKey is { } key && candidate.FirstKey != key ||
                !float.IsFinite(candidate.DistanceSquared) || candidate.DistanceSquared < 0f)
            {
                continue;
            }

            if (closest is null || candidate.DistanceSquared < closest.Value.DistanceSquared)
            {
                closest = candidate;
            }
        }

        return closest;
    }
}