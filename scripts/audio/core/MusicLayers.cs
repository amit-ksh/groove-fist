namespace RoninRumble.Audio.Core;

/// <summary>Which in-game music parts should be audible.</summary>
public readonly record struct MusicLayers(bool IntenseTrack, bool Drive, bool Peak, bool Heartbeat);
