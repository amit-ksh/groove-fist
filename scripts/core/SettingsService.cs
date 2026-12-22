using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace RoninRumble.Core;

public partial class SettingsService : Node
{
    private const string DefaultSettingsPath = "user://settings.json";

    private string _settingsPath = DefaultSettingsPath;

    /// <summary>Keyboard actions the player can rebind (GDD 4.1). Each keeps its non-keyboard and alternate events.</summary>
    public static readonly string[] RebindableActions =
    {
        "dir_up", "dir_down", "dir_left", "dir_right", "act_a", "act_b", "act_c", "act_d",
        "lock_on", "overdrive", "pause", "retry"
    };

    private readonly Dictionary<string, long> _defaultKeys = new();

    public event Action<GameSettings>? Changed;

    public GameSettings CurrentSettings { get; private set; } = new();

    /// <summary>The primary key each rebindable action ships with, from project.godot.</summary>
    public IReadOnlyDictionary<string, long> DefaultKeys => _defaultKeys;

    /// <summary>"settings=user://other.json" after "--" redirects settings, so scene tests ignore the player's file.</summary>
    public override void _Ready()
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            if (argument.StartsWith("settings=", StringComparison.Ordinal))
            {
                _settingsPath = argument[9..];
            }
        }

        foreach (var action in RebindableActions)
        {
            if (PrimaryKey(action) is { } key)
            {
                _defaultKeys[action] = (long)key.PhysicalKeycode;
            }
        }

        CurrentSettings = Load();
        ApplySettings();
    }

    public void SetVolume(string busName, double volume)
    {
        Update(busName switch
        {
            "Master" => CurrentSettings with { MasterVolume = volume },
            "Music" => CurrentSettings with { MusicVolume = volume },
            "SFX" => CurrentSettings with { SfxVolume = volume },
            _ => CurrentSettings
        });
    }

    /// <summary>Applies new settings at once (saving happens when a settings panel closes).</summary>
    public void Update(GameSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        CurrentSettings = settings;
        ApplySettings();
        Changed?.Invoke(CurrentSettings);
    }

    public void Rebind(string action, Key physicalKey) =>
        Update(CurrentSettings with { KeyBindings = KeyBindingRules.Assign(CurrentSettings.KeyBindings, _defaultKeys, action, (long)physicalKey) });

    public void ResetBindings() => Update(CurrentSettings with { KeyBindings = new Dictionary<string, long>() });

    public Key KeyFor(string action) =>
        CurrentSettings.KeyBindings.TryGetValue(action, out var code) ? (Key)code :
        _defaultKeys.TryGetValue(action, out var key) ? (Key)key : Key.None;

    public bool Save()
    {
        var path = ProjectSettings.GlobalizePath(_settingsPath);
        var temporaryPath = path + ".tmp";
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
        var path = ProjectSettings.GlobalizePath(_settingsPath);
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
        foreach (var action in RebindableActions)
        {
            if (PrimaryKey(action) is { } primary && KeyFor(action) is var key && key != Key.None)
            {
                primary.PhysicalKeycode = key;
            }
        }
    }

    /// <summary>The first keyboard event of an action is the rebindable one; arrows and pad buttons stay.</summary>
    private static InputEventKey? PrimaryKey(string action)
    {
        if (!InputMap.HasAction(action))
        {
            return null;
        }

        foreach (var inputEvent in InputMap.ActionGetEvents(action))
        {
            if (inputEvent is InputEventKey key)
            {
                return key;
            }
        }

        return null;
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
}
