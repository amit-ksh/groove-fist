using System;

namespace RoninRumble.Gameplay.Core;

/// <summary>
/// How an enemy covers the distance to the hero: cruise, an optional pause at a fraction of the way
/// (the Dasher's telegraph), then a dash for the rest. <see cref="TotalSeconds"/> feeds the speed bonus.
/// </summary>
public readonly record struct ApproachPlan(float CruiseSpeed, float DashSpeed, float PauseAtDistance, float PauseSeconds)
{
    public float TotalSeconds(float distance) =>
        PauseSeconds <= 0f
            ? distance / CruiseSpeed
            : PauseAtDistance / CruiseSpeed + PauseSeconds + (distance - PauseAtDistance) / DashSpeed;

    public static ApproachPlan Create(
        float distance,
        float approachSeconds,
        float speedMultiplier,
        float pauseAtFraction = 0f,
        float pauseSeconds = 0f,
        float dashMultiplier = 1f)
    {
        if (!float.IsFinite(distance) || distance < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(distance));
        }

        if (!float.IsFinite(approachSeconds) || approachSeconds <= 0f ||
            !float.IsFinite(speedMultiplier) || speedMultiplier <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(approachSeconds), "Approach time and speed must be positive.");
        }

        if (!float.IsFinite(pauseAtFraction) || pauseAtFraction is < 0f or >= 1f ||
            !float.IsFinite(pauseSeconds) || pauseSeconds < 0f ||
            !float.IsFinite(dashMultiplier) || dashMultiplier <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(pauseAtFraction), "Pause and dash settings are out of range.");
        }

        var cruise = MathF.Max(distance, 0.001f) / approachSeconds * speedMultiplier;
        var pauses = pauseAtFraction > 0f && pauseSeconds > 0f;
        return new ApproachPlan(
            cruise,
            pauses ? cruise * dashMultiplier : cruise,
            pauses ? distance * pauseAtFraction : 0f,
            pauses ? pauseSeconds : 0f);
    }
}
