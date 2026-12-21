using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using PulseRonin.Gameplay.Core;

namespace PulseRonin.Core;

public partial class SaveSystem : Node
{
    private const string SavePath = "user://save.json";
    private const string TemporarySavePath = "user://save.tmp";

    private Leaderboard _leaderboard = new();

    public IReadOnlyList<LeaderboardEntry> HighScores => _leaderboard.Entries;

    public override void _Ready() => Load();

    public bool TrySubmitScore(
        string name,
        long score,
        int tier,
        int bestStreak,
        long seed,
        bool assisted = false)
    {
        var entry = new LeaderboardEntry(name, score, tier, bestStreak, DateTimeOffset.UtcNow, seed, assisted);
        return TrySubmitScore(entry);
    }

    public bool TrySubmitScore(LeaderboardEntry entry)
    {
        var updatedLeaderboard = new Leaderboard(_leaderboard.Entries);
        if (!updatedLeaderboard.TryAdd(entry) || !Save(updatedLeaderboard))
        {
            return false;
        }

        _leaderboard = updatedLeaderboard;
        return true;
    }

    private void Load()
    {
        var path = ProjectSettings.GlobalizePath(SavePath);
        if (!File.Exists(path))
        {
            _leaderboard = new Leaderboard();
            return;
        }

        try
        {
            _leaderboard = Leaderboard.FromJson(File.ReadAllText(path));
        }
        catch (IOException exception)
        {
            GD.PushWarning($"Could not read the local leaderboard: {exception.Message}");
            _leaderboard = new Leaderboard();
        }
        catch (UnauthorizedAccessException exception)
        {
            GD.PushWarning($"Could not read the local leaderboard: {exception.Message}");
            _leaderboard = new Leaderboard();
        }
    }

    private bool Save(Leaderboard leaderboard)
    {
        var path = ProjectSettings.GlobalizePath(SavePath);
        var temporaryPath = ProjectSettings.GlobalizePath(TemporarySavePath);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporaryPath, leaderboard.ToJson());
            File.Move(temporaryPath, path, true);
            return true;
        }
        catch (IOException exception)
        {
            GD.PushError($"Could not save the local leaderboard: {exception.Message}");
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            GD.PushError($"Could not save the local leaderboard: {exception.Message}");
            return false;
        }
    }
}