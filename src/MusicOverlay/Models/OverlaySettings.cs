using System.IO;
using System.Text.Json.Serialization;

namespace MusicOverlay.Models;

public sealed class OverlaySettings
{
    public double Left { get; set; } = 32;
    public double Top { get; set; } = 80;
    public double Width { get; set; } = 380;
    public double Opacity { get; set; } = 0.96;
    public string AccentColor { get; set; } = "#FF9A7BFF";
    public double CornerRadius { get; set; } = 24;
    public bool IsCompact { get; set; }
    public bool ShowControls { get; set; } = true;
    public bool ArtworkOnTop { get; set; }
    public bool IsLocked { get; set; }

    [JsonIgnore]
    public string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MusicOverlay",
        "settings.json");
}
