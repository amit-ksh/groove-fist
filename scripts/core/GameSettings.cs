using System;
using System.Text.Json;

namespace PulseRonin.Core;

public sealed record GameSettings
{
    public GameSettings(double masterVolume = 1d, double musicVolume = 1d, double sfxVolume = 1d)
    {
        MasterVolume = NormalizeVolume(masterVolume);
        MusicVolume = NormalizeVolume(musicVolume);
        SfxVolume = NormalizeVolume(sfxVolume);
    }

    public double MasterVolume { get; }
    public double MusicVolume { get; }
    public double SfxVolume { get; }

    public string ToJson() => JsonSerializer.Serialize(this, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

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

            return new GameSettings(
                ReadVolume(root, "masterVolume"),
                ReadVolume(root, "musicVolume"),
                ReadVolume(root, "sfxVolume"));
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

    private static double ReadVolume(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var volume)
            ? volume
            : 1d;

    private static double NormalizeVolume(double volume) =>
        double.IsFinite(volume) ? Math.Clamp(volume, 0d, 1d) : 1d;
}