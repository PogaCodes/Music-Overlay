using System.IO;
using System.Windows.Media.Imaging;
using MusicOverlay.Models;
using Windows.Media.Control;

namespace MusicOverlay.Services;

public sealed class MediaSessionService
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private string? _lastTrackKey;

    public async Task InitializeAsync()
    {
        _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
    }

    public async Task RefreshAsync(TrackInfo track)
    {
        if (_manager is null)
            return;

        var sessions = _manager.GetSessions();
        var session = sessions.FirstOrDefault(s => s.GetPlaybackInfo()?.PlaybackStatus ==
                                                   GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                      ?? _manager.GetCurrentSession()
                      ?? sessions.FirstOrDefault();

        if (session is null)
        {
            track.HasSession = false;
            track.IsPlaying = false;
            track.Title = "Nothing playing";
            track.Artist = "Start music in any app";
            track.Album = string.Empty;
            track.Source = "Waiting for a media session";
            track.SourceInitial = "♪";
            track.Artwork = null;
            track.Position = TimeSpan.Zero;
            track.Duration = TimeSpan.Zero;
            _lastTrackKey = null;
            return;
        }

        var properties = await session.TryGetMediaPropertiesAsync();
        var title = string.IsNullOrWhiteSpace(properties.Title) ? "Unknown track" : properties.Title;
        var artist = string.IsNullOrWhiteSpace(properties.Artist) ? "Unknown artist" : properties.Artist;
        var source = GetFriendlySource(session.SourceAppUserModelId);
        var key = $"{session.SourceAppUserModelId}|{title}|{artist}|{properties.AlbumTitle}";

        track.HasSession = true;
        track.Title = title;
        track.Artist = artist;
        track.Album = properties.AlbumTitle ?? string.Empty;
        track.Source = source;
        track.SourceInitial = source.Length == 0 ? "♪" : source[..1].ToUpperInvariant();
        track.IsPlaying = session.GetPlaybackInfo()?.PlaybackStatus ==
                          GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

        if (_lastTrackKey != key)
        {
            track.Artwork = await LoadArtworkAsync(properties.Thumbnail);
            _lastTrackKey = key;
        }

        var timeline = session.GetTimelineProperties();
        track.Position = timeline.Position;
        track.Duration = timeline.EndTime - timeline.StartTime;
    }

    public async Task TogglePlaybackAsync()
    {
        var session = GetActiveSession();
        if (session is not null)
            await session.TryTogglePlayPauseAsync();
    }

    public async Task SkipNextAsync()
    {
        var session = GetActiveSession();
        if (session is not null)
            await session.TrySkipNextAsync();
    }

    public async Task SkipPreviousAsync()
    {
        var session = GetActiveSession();
        if (session is not null)
            await session.TrySkipPreviousAsync();
    }

    private GlobalSystemMediaTransportControlsSession? GetActiveSession()
    {
        if (_manager is null)
            return null;
        return _manager.GetSessions().FirstOrDefault(s => s.GetPlaybackInfo()?.PlaybackStatus ==
                   GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
               ?? _manager.GetCurrentSession()
               ?? _manager.GetSessions().FirstOrDefault();
    }

    private static string GetFriendlySource(string appId)
    {
        var id = appId.ToLowerInvariant();
        if (id.Contains("spotify")) return "Spotify";
        if (id.Contains("applemusic") || id.Contains("apple.music")) return "Apple Music";
        if (id.Contains("youtube")) return "YouTube Music";
        if (id.Contains("chrome")) return "Google Chrome";
        if (id.Contains("msedge") || id.Contains("edge")) return "Microsoft Edge";
        if (id.Contains("firefox")) return "Firefox";
        if (id.Contains("brave")) return "Brave";
        if (id.Contains("vlc")) return "VLC media player";
        if (id.Contains("music")) return "Music";
        var sourceName = appId.Split('!')[0];
        if (sourceName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            sourceName = Path.GetFileNameWithoutExtension(sourceName);
        var leaf = sourceName.Split('.').LastOrDefault();
        return string.IsNullOrWhiteSpace(leaf) ? "Media session" : leaf;
    }

    private static async Task<BitmapImage?> LoadArtworkAsync(
        Windows.Storage.Streams.IRandomAccessStreamReference? thumbnail)
    {
        if (thumbnail is null)
            return null;

        try
        {
            using var stream = (await thumbnail.OpenReadAsync()).AsStreamForRead();
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
