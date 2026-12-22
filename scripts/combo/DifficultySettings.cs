using System;

namespace RoninRumble.Combos;

/// <summary>
/// How hard the run is at one moment (GDD 7): combo budget, how many enemies stay on the street, how soon a fallen
/// enemy is replaced, how fast they walk in, which combo kinds may appear and how often a modifier does.
/// </summary>
public readonly record struct DifficultySettings
{
    private const ComboUnlocks AllUnlocks = ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold |
        ComboUnlocks.Mash | ComboUnlocks.Reverse | ComboUnlocks.Mirror | ComboUnlocks.Decoy;

    public DifficultySettings(
        float budgetMin,
        float budgetMax,
        int population,
        float respawnDelay,
        float approachTime,
        ComboUnlocks unlocks,
        float modifierChance)
    {
        if (!float.IsFinite(budgetMin) || !float.IsFinite(budgetMax) || budgetMin <= 0f || budgetMax < budgetMin)
        {
            throw new ArgumentOutOfRangeException(nameof(budgetMin), "Budget range must be finite, positive, and ordered.");
        }

        if (population < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(population));
        }

        if (!float.IsFinite(respawnDelay) || respawnDelay < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(respawnDelay));
        }

        if (!float.IsFinite(approachTime) || approachTime <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(approachTime));
        }

        if ((unlocks & ~AllUnlocks) != 0 || (unlocks & ComboUnlocks.Tap) == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unlocks), "Tap must be unlocked and no unknown flags may be set.");
        }

        if (!float.IsFinite(modifierChance) || modifierChance is < 0f or > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(modifierChance));
        }

        BudgetMin = budgetMin;
        BudgetMax = budgetMax;
        Population = population;
        RespawnDelay = respawnDelay;
        ApproachTime = approachTime;
        Unlocks = unlocks;
        ModifierChance = modifierChance;
    }

    public float BudgetMin { get; init; }
    public float BudgetMax { get; init; }

    /// <summary>Enemies kept on the street: a kill or a contact queues a replacement.</summary>
    public int Population { get; init; }

    /// <summary>Seconds from a kill (or contact) to its replacement walking in.</summary>
    public float RespawnDelay { get; init; }

    /// <summary>Seconds a Gremlin takes from the spawn ring to the hero.</summary>
    public float ApproachTime { get; init; }
    public ComboUnlocks Unlocks { get; init; }
    public float ModifierChance { get; init; }
}
