namespace PulseRonin.Audio.Core;

/// <summary>AUDIO.md section 3: Base always, Drive from tier 3, Peak from tier 5 or in Overdrive.</summary>
public static class MusicMix
{
    public const int DriveTier = 3;
    public const int PeakTier = 5;
    public const int IntenseTrackTier = 7;

    public static MusicLayers For(int tier, int lives, bool overdrive)
    {
        // At one life the Peak layer drops and the heartbeat takes its place.
        var lastLife = lives == 1;
        return new MusicLayers(
            tier >= IntenseTrackTier,
            tier >= DriveTier,
            !lastLife && (tier >= PeakTier || overdrive),
            lastLife);
    }
}
