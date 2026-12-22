using System;
using Godot;
using RoninRumble.Gameplay;
using RoninRumble.Gameplay.Core;

namespace RoninRumble.Tests;

/// <summary>Shared helpers for the rhythm scene tests: one-wave configs and strikes at exact beat offsets.</summary>
public static class RhythmKit
{
    /// <summary>A single held-open wave spawning only <paramref name="types"/>.</summary>
    public static DifficultyConfig Config(string types, float notesPerBar = 1f, float approachBeats = 6f,
        float diagonalChance = 0f, int maxOnScreen = 8, float bpm = 128f)
    {
        var wave = new DifficultyWaveData
        {
            Wave = 1, Bpm = bpm, ApproachBeats = approachBeats, NotesPerBar = notesPerBar, DiagonalChance = diagonalChance,
            MaxOnScreen = maxOnScreen, EnemyTypes = new Godot.Collections.Array<string>(types.Split(','))
        };
        return new DifficultyConfig { Waves = new Godot.Collections.Array<DifficultyWaveData> { wave }, WardenEveryWaves = 0 };
    }

    /// <summary>Strikes the enemy's lane as if the keys went down <paramref name="offsetSeconds"/> from its arrival.</summary>
    public static Judgment Strike(Node game, EnemyController enemy, double offsetSeconds = 0d) =>
        game.GetNode<GameController>("GameController").Strike(Lanes.Keys(enemy.Lane), enemy.ArrivalTime + offsetSeconds);

    /// <summary>Strikes <paramref name="lane"/> at the conductor's current time.</summary>
    public static Judgment StrikeNow(Node game, int lane) =>
        game.GetNode<GameController>("GameController")
            .Strike(Lanes.Keys(lane), game.GetNode<RhythmConductor>("Conductor").Now);

    public static void Check(bool success, string reason)
    {
        if (!success)
        {
            throw new InvalidOperationException(reason);
        }
    }
}
