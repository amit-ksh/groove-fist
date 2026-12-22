namespace RoninRumble.Combos;

public static class MasteredUnlocks
{
    /// <summary>
    /// GDD 9.3: Overdrive tags only use already-mastered types, so drop the modifiers and the newest
    /// element type (unless that would leave nothing but Tap's own unlock).
    /// </summary>
    public static ComboUnlocks For(ComboUnlocks unlocks)
    {
        var elements = unlocks & (ComboUnlocks.Tap | ComboUnlocks.Chord | ComboUnlocks.Hold | ComboUnlocks.Mash);
        foreach (var newest in new[] { ComboUnlocks.Mash, ComboUnlocks.Hold, ComboUnlocks.Chord })
        {
            if ((elements & newest) != 0)
            {
                return elements & ~newest;
            }
        }

        return elements;
    }
}
