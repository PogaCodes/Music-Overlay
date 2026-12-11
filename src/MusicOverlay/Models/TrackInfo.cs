using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace MusicOverlay.Models;

public sealed class TrackInfo : INotifyPropertyChanged
{
    private string _title = "Nothing playing";
    private string _artist = "Start music in any app";
    private string _album = string.Empty;
    private string _source = "Waiting for a media session";
    private string _sourceInitial = "♪";
    private ImageSource? _artwork;
    private TimeSpan _position;
    private TimeSpan _duration;
    private bool _isPlaying;
    private bool _hasSession;

    public string Title { get => _title; set => Set(ref _title, value); }
    public string Artist { get => _artist; set => Set(ref _artist, value); }
    public string Album { get => _album; set => Set(ref _album, value); }
    public string Source { get => _source; set => Set(ref _source, value); }
    public string SourceInitial { get => _sourceInitial; set => Set(ref _sourceInitial, value); }
    public ImageSource? Artwork { get => _artwork; set => Set(ref _artwork, value); }
    public TimeSpan Position { get => _position; set { if (Set(ref _position, value)) OnPropertyChanged(nameof(Progress)); } }
    public TimeSpan Duration { get => _duration; set { if (Set(ref _duration, value)) OnPropertyChanged(nameof(Progress)); } }
    public bool IsPlaying { get => _isPlaying; set => Set(ref _isPlaying, value); }
    public bool HasSession { get => _hasSession; set => Set(ref _hasSession, value); }
    public double Progress => Duration.TotalSeconds <= 0 ? 0 : Math.Clamp(Position.TotalSeconds / Duration.TotalSeconds, 0, 1);
    public string PositionText => Format(Position);
    public string DurationText => Format(Duration);

    public event PropertyChangedEventHandler? PropertyChanged;

    private static string Format(TimeSpan value) => $"{(int)value.TotalMinutes}:{value.Seconds:00}";

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(name);
        if (name is nameof(Position) or nameof(Duration))
        {
            OnPropertyChanged(nameof(PositionText));
            OnPropertyChanged(nameof(DurationText));
        }
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
