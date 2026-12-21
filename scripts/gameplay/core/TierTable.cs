using System;
using System.Collections.Generic;
using PulseRonin.Combos;

namespace PulseRonin.Gameplay.Core;

public sealed class TierTable
{
    private readonly TierSettings[] _tiers;

    public TierTable(IReadOnlyList<TierSettings> tiers)
    {
        ArgumentNullException.ThrowIfNull(tiers);
        if (tiers.Count == 0)
        {
            throw new ArgumentException("At least one tier must be configured.", nameof(tiers));
        }

        _tiers = new TierSettings[tiers.Count];
        for (var index = 0; index < tiers.Count; index++)
        {
            if (tiers[index].Tier != index + 1)
            {
                throw new ArgumentException("Configured tiers must be sequential and start at tier 1.", nameof(tiers));
            }

            _tiers[index] = tiers[index];
        }
    }

    public TierSettings Get(int tier)
    {
        if (tier < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(tier));
        }

        if (tier <= _tiers.Length)
        {
            return _tiers[tier - 1];
        }

        var last = _tiers[^1];
        var stepsPastLast = tier - last.Tier;
        return new TierSettings(
            tier,
            last.BudgetMin + 0.75f * stepsPastLast,
            last.BudgetMax + 0.75f * stepsPastLast,
            Math.Min(8, last.MaxOnScreen + stepsPastLast / 2),
            Math.Max(0.6f, last.SpawnInterval - 0.08f * stepsPastLast),
            Math.Max(2.2f, last.ApproachTime - 0.35f * stepsPastLast),
            last.Unlocks,
            Math.Min(0.4f, last.ModifierChance + 0.05f * stepsPastLast));
    }
}