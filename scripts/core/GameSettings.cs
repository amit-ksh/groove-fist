using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace RoninRumble.Core;

/// <summary>Everything in user://settings.json. Every value is normalised on the way in, so bad files cannot break play.</summary>
public sealed record GameSettings
{
    private readonly double _master = 1d;
    private readonly double _music = 1d;
    private readonly double _sfx = 1d;
    private readonly double _shake = 1d;
    private readonly GlyphSize _glyphSize = GlyphSize.Medium;
    private readonly IReadOnlyDictionary<string, long> _keyBindings = new Dictionary<string, long>();

    public GameSettings(double masterVolume = 1d, double musicVolume = 1d, double sfxVolume = 1d)
    {
        MasterVolume = masterVolume;
        MusicVolume = musicVolume;
        SfxVolume = sfxVolume;
    }

    public double MasterVolume { get => _master; init => _master = NormalizeVolume(value); }
    public double MusicVolume { get => _music; init => _music = NormalizeVolume(value); }
    public double SfxVolume { get => _sfx; init => _sfx = NormalizeVolume(value); }

    /// <summary>Camera shake, 0 (off) to 1 (full).</summary>
    public double ShakeScale { get => _shake; init => _shake = NormalizeVolume(value); }

    /// <summary>Dims the damage vignette and boss finisher flashes.</summary>
    public bool ReduceFlashes { get; init; }

    public GlyphSize GlyphSize { get => _glyphSize; init => _glyphSize = Enum.IsDefined(value) ? value : GlyphSize.Medium; }

    /// <summary>Solid backplates and heavier outlines behind combo tags.</summary>
    public bool HighContrast { get; init; }

    /// <summary>GDD 8.3 and 14: slower enemies and dynamic easing; Assisted runs never enter a leaderboard.</summary>
    public bool AssistMode { get; init; }

    /// <summary>Keyboard rebinds: action name to physical keycode. Missing actions keep their defaults.</summary>
    public IReadOnlyDictionary<string, long> KeyBindings
    {
        get => _keyBindings;
        init => _keyBindings = value is null
            ? new Dictionary<string, long>()
            : value.Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && pair.Value > 0)
                .ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    public double GlyphScale => GlyphSize switch
    {
        GlyphSize.Small => 0.82,
        GlyphSize.Large => 1.25,
        _ => 1d
    };

    public bool Equals(GameSettings? other) =>
        other is not null &&
        MasterVolume.Equals(other.MasterVolume) && MusicVolume.Equals(other.MusicVolume) && SfxVolume.Equals(other.SfxVolume) &&
        ShakeScale.Equals(other.ShakeScale) && ReduceFlashes == other.ReduceFlashes && GlyphSize == other.GlyphSize &&
        HighContrast == other.HighContrast && AssistMode == other.AssistMode &&
        KeyBindings.Count == other.KeyBindings.Count &&
        KeyBindings.All(pair => other.KeyBindings.TryGetValue(pair.Key, out var code) && code == pair.Value);

    public override int GetHashCode() =>
        HashCode.Combine(MasterVolume, MusicVolume, SfxVolume, ShakeScale, ReduceFlashes, GlyphSize, HighContrast, AssistMode);

    public string ToJson() => JsonSerializer.Serialize(new
    {
        masterVolume = MasterVolume,
        musicVolume = MusicVolume,
        sfxVolume = SfxVolume,
        shakeScale = ShakeScale,
        reduceFlashes = ReduceFlashes,
        glyphSize = GlyphSize.ToString(),
        highContrast = HighContrast,
        assistMode = AssistMode,
        keyBindings = KeyBindings
    });

    public static GameSettings FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new GameSettings();
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new GameSettings();
            }

            return new GameSettings(ReadNumber(root, "masterVolume"), ReadNumber(root, "musicVolume"), ReadNumber(root, "sfxVolume"))
            {
                ShakeScale = ReadNumber(root, "shakeScale"),
                ReduceFlashes = ReadBool(root, "reduceFlashes"),
                GlyphSize = root.TryGetProperty("glyphSize", out var size) && size.ValueKind == JsonValueKind.String &&
                            Enum.TryParse<GlyphSize>(size.GetString(), true, out var parsed) ? parsed : GlyphSize.Medium,
                HighContrast = ReadBool(root, "highContrast"),
                AssistMode = ReadBool(root, "assistMode"),
                KeyBindings = ReadBindings(root)
            };
        }
        catch (JsonException)
        {
            return new GameSettings();
        }
    }

    public static double LinearToDecibels(double linearVolume)
    {
        var volume = NormalizeVolume(linearVolume);
        return volume <= 0d ? -80d : 20d * Math.Log10(volume);
    }

    private static Dictionary<string, long> ReadBindings(JsonElement root)
    {
        var bindings = new Dictionary<string, long>();
        if (root.TryGetProperty("keyBindings", out var map) && map.ValueKind == JsonValueKind.Object)
        {
            foreach (var pair in map.EnumerateObject())
            {
                if (pair.Value.ValueKind == JsonValueKind.Number && pair.Value.TryGetInt64(out var code) && code > 0)
                {
                    bindings[pair.Name] = code;
                }
            }
        }

        return bindings;
    }

    private static double ReadNumber(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Number &&
        property.TryGetDouble(out var value)
            ? value
            : 1d;

    private static bool ReadBool(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.True;

    private static double NormalizeVolume(double volume) =>
        double.IsFinite(volume) ? Math.Clamp(volume, 0d, 1d) : 1d;
}
