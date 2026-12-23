using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using GrooveFist.Gameplay.Core;

namespace GrooveFist.Core;

public partial class SaveSystem : Node
{
    private const string DefaultSavePath = "user://save.json";

    private SaveData _data = new();
    private string _savePath = DefaultSavePath;

    public IReadOnlyList<LeaderboardEntry> HighScores => _data.HighScores.Entries;
    public bool TutorialDone => _data.TutorialDone;
    public bool TargetHintShown => _data.TargetHintShown;
    public int Runs => _data.Runs;
    public string? LastPlayer => _data.LastPlayer;

    /// <summary>The saved display name for <paramref name="name"/>, or null if no one has played under it yet.</summary>
    public string? FindPlayer(string? name) => _data.Players.Find(name);

    /// <summary>Adds the player if new and pre-fills their name next time; returns false if the save failed.</summary>
    public bool RecordPlayer(string name) => Update(data =>
    {
        data.LastPlayer = data.Players.Add(name) ?? data.LastPlayer;
        return true;
    });

    /// <summary>"save=user://other.json" after "--" redirects saves, so scene tests never touch the player's file.</summary>
    public override void _Ready()
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            if (argument.StartsWith("save=", StringComparison.Ordinal))
            {
                _savePath = argument[5..];
            }
        }

        Load();
    }

    public bool TrySubmitScore(
        string name,
        long score,
        int survivedSeconds,
        int bestStreak,
        long seed,
        bool assisted = false)
    {
        var entry = new LeaderboardEntry(name, score, survivedSeconds, bestStreak, DateTimeOffset.UtcNow, seed, assisted);
        return TrySubmitScore(entry);
    }

    public bool TrySubmitScore(LeaderboardEntry entry) => Update(data => data.HighScores.TryAdd(entry));

    public void MarkTutorialDone() => Update(data => data.TutorialDone = true);

    public void MarkTargetHintShown() => Update(data => data.TargetHintShown = true);

    public void RecordRun(int kills) => Update(data =>
    {
        data.RecordRun(kills);
        return true;
    });

    /// <summary>Changes a copy and keeps it only once it is on disk, so a failed write never half-applies.</summary>
    private bool Update(Func<SaveData, bool> change)
    {
        var updated = _data.Copy();
        if (!change(updated) || !Save(updated))
        {
            return false;
        }

        _data = updated;
        return true;
    }

    private void Load()
    {
        var path = ProjectSettings.GlobalizePath(_savePath);
        if (!File.Exists(path))
        {
            _data = new SaveData();
            return;
        }

        try
        {
            _data = SaveData.FromJson(File.ReadAllText(path));
        }
        catch (IOException exception)
        {
            GD.PushWarning($"Could not read the save file: {exception.Message}");
            _data = new SaveData();
        }
        catch (UnauthorizedAccessException exception)
        {
            GD.PushWarning($"Could not read the save file: {exception.Message}");
            _data = new SaveData();
        }
    }

    private bool Save(SaveData data)
    {
        var path = ProjectSettings.GlobalizePath(_savePath);
        var temporaryPath = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporaryPath, data.ToJson());
            File.Move(temporaryPath, path, true);
            return true;
        }
        catch (IOException exception)
        {
            GD.PushError($"Could not save: {exception.Message}");
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            GD.PushError($"Could not save: {exception.Message}");
            return false;
        }
    }
}
