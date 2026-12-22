using System;
using System.Collections.Generic;
using RoninRumble.Combos;

namespace RoninRumble.Gameplay.Core;

public static class TargetSelector
{
    /// <param name="Angle">Clockwise screen angle around the hero in radians, 0 = up (north).</param>
    public readonly record struct Candidate(
        int Id, float DistanceSquared, GameKey FirstKey, bool IsActive = true, bool IsDecoy = false, float Angle = 0f);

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

        // Auto-targeting never picks a decoy; only pressing its first key (a mistake) can.
        return FindClosest(candidates, null)?.Id;
    }

    /// <summary>Lock-on: the next non-decoy enemy clockwise from the current target (or from north).</summary>
    public static int? NextClockwise(IReadOnlyList<Candidate> candidates, int? currentTargetId)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var from = -1f;
        for (var index = 0; index < candidates.Count; index++)
        {
            if (candidates[index].Id == currentTargetId && candidates[index].IsActive)
            {
                from = candidates[index].Angle;
            }
        }

        Candidate? next = null;
        Candidate? first = null;
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (!candidate.IsActive || candidate.IsDecoy || candidate.Id == currentTargetId)
            {
                continue;
            }

            if (first is null || candidate.Angle < first.Value.Angle)
            {
                first = candidate;
            }

            if (candidate.Angle > from && (next is null || candidate.Angle < next.Value.Angle))
            {
                next = candidate;
            }
        }

        return (next ?? first)?.Id ?? currentTargetId;
    }

    private static Candidate? FindClosest(IReadOnlyList<Candidate> candidates, GameKey? firstKey)
    {
        Candidate? closest = null;
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (!candidate.IsActive ||
                firstKey is null && candidate.IsDecoy ||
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