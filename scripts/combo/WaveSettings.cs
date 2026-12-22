using System;

namespace RoninRumble.Combos;

public readonly record struct WaveSettings
{
    private const ComboUnlocks AllUnlocks = ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold |
        ComboUnlocks.Mash | ComboUnlocks.Reverse | ComboUnlocks.Mirror | ComboUnlocks.Decoy;

    public WaveSettings(
        int wave,
        float budgetMin,
        float budgetMax,
        int maxOnScreen,
        float spawnInterval,
        float approachTime,
        ComboUnlocks unlocks,
        float modifierChance)
    {
        if (wave < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(wave));
        }

        if (!float.IsFinite(budgetMin) || !float.IsFinite(budgetMax) || budgetMin <= 0f || budgetMax < budgetMin)
        {
            throw new ArgumentOutOfRangeException(nameof(budgetMin), "Budget range must be finite, positive, and ordered.");
        }

        if (maxOnScreen < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxOnScreen));
        }

        if (!float.IsFinite(spawnInterval) || spawnInterval <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(spawnInterval));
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

        Wave = wave;
        BudgetMin = budgetMin;
        BudgetMax = budgetMax;
        MaxOnScreen = maxOnScreen;
        SpawnInterval = spawnInterval;
        ApproachTime = approachTime;
        Unlocks = unlocks;
        ModifierChance = modifierChance;
    }

    public int Wave { get; }
    public float BudgetMin { get; }
    public float BudgetMax { get; }
    public int MaxOnScreen { get; }
    public float SpawnInterval { get; }
    public float ApproachTime { get; }
    public ComboUnlocks Unlocks { get; }
    public float ModifierChance { get; }
}