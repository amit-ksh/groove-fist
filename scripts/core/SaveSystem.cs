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

    /// <summary>The registered display name for <paramref name="name"/>, or null if nobody has claimed it.</summary>
    public string? FindPlayer(string? name) => _data.Accounts.Find(name);

    public bool VerifyPlayer(string? name, string? password) => _data.Accounts.Verify(name, password);

    /// <summary>Claims a new name; kept only once it is on disk.</summary>
    public RegisterResult RegisterPlayer(string? name, string? password)
    {
        var result = RegisterResult.InvalidName;
        var saved = Update(data =>
        {
            result = data.Accounts.Register(name, password);
            return result == RegisterResult.Created;
        });
        return result == RegisterResult.Created && !saved ? RegisterResult.SaveFailed : result;
    }

    public void SetLastPlayer(string name) => Update(data =>
    {
        data.LastPlayer = name;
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
