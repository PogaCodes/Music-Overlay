using System.IO;
using System.Text.Json;
using MusicOverlay.Models;

namespace MusicOverlay.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public OverlaySettings Load()
    {
        var defaults = new OverlaySettings();
        try
        {
            if (!File.Exists(defaults.SettingsPath))
                return defaults;

            var settings = JsonSerializer.Deserialize<OverlaySettings>(
                File.ReadAllText(defaults.SettingsPath));
            return settings ?? defaults;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return defaults;
        }
    }

    public void Save(OverlaySettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settings.SettingsPath)!);
        File.WriteAllText(settings.SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
