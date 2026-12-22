namespace RoninRumble.Audio.Core;

/// <summary>AUDIO.md section 3: Base always, Drive from wave 3, Peak from wave 5 or in Overdrive.</summary>
public static class MusicMix
{
    public const int DriveWave = 3;
    public const int PeakWave = 5;
    public const int IntenseTrackWave = 7;

    public static MusicLayers For(int wave, int lives, bool overdrive)
    {
        // At one life the Peak layer drops and the heartbeat takes its place.
        var lastLife = lives == 1;
        return new MusicLayers(
            wave >= IntenseTrackWave,
            wave >= DriveWave,
            !lastLife && (wave >= PeakWave || overdrive),
            lastLife);
    }
}
