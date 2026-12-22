namespace RoninRumble.Gameplay.Core;

/// <summary>
/// One wave's rhythm (GDD 8.1). <see cref="NotesPerBar"/> may be fractional: 1.5 alternates bars of one and two.
/// Chances are 0–1.
/// </summary>
public readonly record struct RhythmWave(
    int Wave,
    double Bpm,
    double ApproachBeats,
    double NotesPerBar,
    double OffbeatChance,
    double DoubleChance,
    double DiagonalChance,
    int MaxOnScreen);
