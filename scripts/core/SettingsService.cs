using System;
using System.IO;
using Godot;

namespace PulseRonin.Core;

public partial class SettingsService : Node
{
    private const string SettingsPath = "user://settings.json";
    private const string TemporarySettingsPath = "user://settings.tmp";

    public GameSettings CurrentSettings { get; private set; } = new();

    public override void _Ready()
    {
        CurrentSettings = Load();
        ApplySettings();
    }

    public void SetVolume(string busName, double volume)
    {
        CurrentSettings = busName switch
        {
            "Master" => new GameSettings(volume, CurrentSettings.MusicVolume, CurrentSettings.SfxVolume),
            "Music" => new GameSettings(CurrentSettings.MasterVolume, volume, CurrentSettings.SfxVolume),
            "SFX" => new GameSettings(CurrentSettings.MasterVolume, CurrentSettings.MusicVolume, volume),
            _ => CurrentSettings
        };

        ApplyVolume(busName, GetVolume(busName));
    }

    public bool Save()
    {
        var path = ProjectSettings.GlobalizePath(SettingsPath);
        var temporaryPath = ProjectSettings.GlobalizePath(TemporarySettingsPath);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporaryPath, CurrentSettings.ToJson());
            File.Move(temporaryPath, path, true);
            return true;
        }
        catch (IOException exception)
        {
            GD.PushError($"Could not save settings: {exception.Message}");
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            GD.PushError($"Could not save settings: {exception.Message}");
            return false;
        }
    }

    private GameSettings Load()
    {
        var path = ProjectSettings.GlobalizePath(SettingsPath);
        if (!File.Exists(path))
        {
            return new GameSettings();
        }

        try
        {
            return GameSettings.FromJson(File.ReadAllText(path));
        }
        catch (IOException exception)
        {
            GD.PushWarning($"Could not read settings: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            GD.PushWarning($"Could not read settings: {exception.Message}");
        }

        return new GameSettings();
    }

    private void ApplySettings()
    {
        ApplyVolume("Master", CurrentSettings.MasterVolume);
        ApplyVolume("Music", CurrentSettings.MusicVolume);
        ApplyVolume("SFX", CurrentSettings.SfxVolume);
    }

    private static void ApplyVolume(string busName, double volume)
    {
        // Stingers are music, but sit on their own bus so they can duck the Music bus.
        if (busName == "Music")
        {
            ApplyVolume("Stingers", volume);
        }

        var busIndex = AudioServer.GetBusIndex(busName);
        if (busIndex < 0)
        {
            return;
        }

        AudioServer.SetBusVolumeDb(busIndex, (float)GameSettings.LinearToDecibels(volume));
        AudioServer.SetBusMute(busIndex, volume <= 0d);
    }

    private double GetVolume(string busName) => busName switch
    {
        "Master" => CurrentSettings.MasterVolume,
        "Music" => CurrentSettings.MusicVolume,
        "SFX" => CurrentSettings.SfxVolume,
        _ => 1d
    };
}