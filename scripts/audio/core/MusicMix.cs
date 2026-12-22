namespace RoninRumble.Audio.Core;

/// <summary>
/// AUDIO.md section 3: Base always; Drive, Peak and the faster track come in as the run speeds up (intensity 0 at the
/// start, 1 at the ceiling). Peak also plays in Overdrive.
/// </summary>
public static class MusicMix
{
    public const double DriveIntensity = 0.15;
    public const double PeakIntensity = 0.35;
    public const double IntenseTrackIntensity = 0.7;

    public static MusicLayers For(double intensity, int lives, bool overdrive)
    {
        // At one life the Peak layer drops and the heartbeat takes its place.
        var lastLife = lives == 1;
        return new MusicLayers(
            intensity >= IntenseTrackIntensity,
            intensity >= DriveIntensity,
            !lastLife && (intensity >= PeakIntensity || overdrive),
            lastLife);
    }
}