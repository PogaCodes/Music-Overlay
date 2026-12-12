using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using MusicOverlay.Models;
using MusicOverlay.Services;

namespace MusicOverlay;

public partial class MainWindow : Window
{
    private const int GwlExstyle = -20;
    private const int WsExTransparent = 0x20;
    private readonly SettingsService _settingsService = new();
    private readonly MediaSessionService _mediaService = new();
    private readonly DesktopWallpaperHost _desktopHost = new();
    private readonly OverlaySettings _settings;
    private readonly TrackInfo _track = new();
    private readonly DispatcherTimer _refreshTimer = new() { Interval = TimeSpan.FromMilliseconds(850) };
    private readonly DispatcherTimer _hitTestTimer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly DispatcherTimer _positionSaveTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly DispatcherTimer _desktopRetryTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private ContextMenu? _widgetMenu;
    private MenuItem? _lockMenuItem;
    private bool _refreshing;
    private bool _clickThrough;

    public MainWindow()
    {
        InitializeComponent();
        _settings = _settingsService.Load();
        DataContext = _track;
        _refreshTimer.Tick += async (_, _) => await RefreshTrackAsync();
        _hitTestTimer.Tick += (_, _) => UpdateClickThrough();
        _desktopRetryTimer.Tick += (_, _) => RetryDesktopAttachment();
        _positionSaveTimer.Tick += (_, _) =>
        {
            _positionSaveTimer.Stop();
            _settingsService.Save(_settings);
        };
        Loaded += OnLoaded;
        LocationChanged += (_, _) =>
        {
            SavePosition();
            _desktopHost.UpdatePosition(this);
        };
        SizeChanged += (_, _) => SavePosition();
        Closed += (_, _) =>
        {
            _refreshTimer.Stop();
            _hitTestTimer.Stop();
            _desktopRetryTimer.Stop();
            _positionSaveTimer.Stop();
            _settingsService.Save(_settings);
        };
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplySettings();
        RestorePosition();
        if (!_desktopHost.Attach(this))
            Hide();

        _desktopRetryTimer.Start();
        try
        {
            await _mediaService.InitializeAsync();
            await RefreshTrackAsync();
            _refreshTimer.Start();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unable to initialize Windows media sessions: {ex}");
            _track.Title = "Media detection unavailable";
            _track.Artist = "Check Windows media session access";
            _track.Source = "Windows Media";
        }
        _hitTestTimer.Start();
    }

    private void RetryDesktopAttachment()
    {
        if (_desktopHost.IsAttached(this))
            return;

        if (_desktopHost.Attach(this))
        {
            if (!IsVisible)
                Show();
        }
        else if (IsVisible)
        {
            // Never fall back to a floating window over app content.
            Hide();
        }
    }

    private async Task RefreshTrackAsync()
    {
        if (_refreshing)
            return;

        _refreshing = true;
        try
        {
            var oldTitle = _track.Title;
            await _mediaService.RefreshAsync(_track);
            if (_track.Title != oldTitle && _track.HasSession)
                AnimateTrackChange();
            UpdatePlaybackUi();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unable to refresh Windows media session: {ex}");
            _track.Source = "Media session reconnecting";
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void AnimateTrackChange()
    {
        var animation = new DoubleAnimation(0.35, 1, TimeSpan.FromMilliseconds(280))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        InfoPanel.BeginAnimation(OpacityProperty, animation);
    }

    private void UpdatePlaybackUi()
    {
        PlayGlyph.Text = _track.IsPlaying ? "Ⅱ" : "▶";
        var availableWidth = Math.Max(0, InfoPanel.ActualWidth);
        ProgressFill.Width = availableWidth * _track.Progress;
        ProgressFill.Background = GetAccentBrush();
        PlayButton.Background = GetAccentBrush();
        SourceBadge.Background = GetAccentBrush();
    }

    private void ApplySettings()
    {
        Width = Math.Clamp(_settings.Width, 320, 520);
        Opacity = Math.Clamp(_settings.Opacity, 0.55, 1);
        Shell.CornerRadius = new CornerRadius(Math.Clamp(_settings.CornerRadius, 10, 36));
        if (TryParseAccent(_settings.AccentColor, out var accent))
        {
            Resources["WidgetAccent"] = new SolidColorBrush(accent);
            PlayButton.Background = new SolidColorBrush(accent);
            SourceBadge.Background = new SolidColorBrush(accent);
            ProgressFill.Background = new SolidColorBrush(accent);
        }
        if (_lockMenuItem is not null)
            _lockMenuItem.IsChecked = _settings.IsLocked;
        ApplyLayout();
    }

    private void ApplyLayout()
    {
        ArtworkColumn.Width = _settings.ArtworkOnTop ? new GridLength(1, GridUnitType.Star) : new GridLength(76);
        InfoColumn.Width = _settings.ArtworkOnTop ? new GridLength(1, GridUnitType.Star) : new GridLength(1, GridUnitType.Star);
        ArtworkRow.Height = _settings.ArtworkOnTop ? new GridLength(108) : new GridLength(1, GridUnitType.Star);
        InfoRow.Height = _settings.ArtworkOnTop ? GridLength.Auto : new GridLength(0);
        if (_settings.ArtworkOnTop)
        {
            Grid.SetRow(ArtworkFrame, 0);
            Grid.SetColumn(ArtworkFrame, 0);
            Grid.SetRowSpan(ArtworkFrame, 1);
            ArtworkFrame.Width = 108;
            ArtworkFrame.Height = 88;
            ArtworkFrame.HorizontalAlignment = HorizontalAlignment.Center;
            ArtworkFrame.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(InfoPanel, 1);
            Grid.SetColumn(InfoPanel, 0);
            InfoPanel.Margin = new Thickness(0, 10, 0, 0);
        }
        else
        {
            Grid.SetRow(ArtworkFrame, 0);
            Grid.SetColumn(ArtworkFrame, 0);
            Grid.SetRowSpan(ArtworkFrame, 2);
            ArtworkFrame.Width = 76;
            ArtworkFrame.Height = 76;
            ArtworkFrame.HorizontalAlignment = HorizontalAlignment.Left;
            ArtworkFrame.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(InfoPanel, 0);
            Grid.SetColumn(InfoPanel, 1);
            InfoPanel.Margin = new Thickness(14, 0, 0, 0);
        }

        if (_settings.IsCompact)
        {
            AlbumText.Visibility = Visibility.Collapsed;
            PlaybackArea.Visibility = Visibility.Collapsed;
            Height = 112;
        }
        else
        {
            AlbumText.Visibility = Visibility.Visible;
            PlaybackArea.Visibility = Visibility.Visible;
            TransportControls.Visibility = _settings.ShowControls ? Visibility.Visible : Visibility.Collapsed;
            Height = _settings.ArtworkOnTop ? 300 : 164;
        }
        UpdatePlaybackUi();
    }

    private void RestorePosition()
    {
        var left = _settings.Left;
        var top = _settings.Top;
        var virtualBounds = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!virtualBounds.IntersectsWith(new Rect(left, top, Width, Height)))
        {
            left = SystemParameters.WorkArea.Right - Width - 24;
            top = SystemParameters.WorkArea.Top + 48;
        }
        Left = left;
        Top = top;
    }

    private void SavePosition()
    {
        if (!IsLoaded)
            return;
        _settings.Left = Left;
        _settings.Top = Top;
        _settings.Width = Width;
        _positionSaveTimer.Stop();
        _positionSaveTimer.Start();
    }

    private void UpdateClickThrough()
    {
        var source = (HwndSource?)PresentationSource.FromVisual(this);
        if (source is null || !IsLoaded || !_desktopHost.IsAttached(this))
            return;
        var cursor = GetCursorPosition();
        var origin = PointToScreen(new Point(0, 0));
        var inside = cursor.X >= origin.X && cursor.X <= origin.X + ActualWidth * VisualTreeHelper.GetDpi(this).DpiScaleX
                     && cursor.Y >= origin.Y && cursor.Y <= origin.Y + ActualHeight * VisualTreeHelper.GetDpi(this).DpiScaleY;
        var shouldPassThrough = !inside && Mouse.LeftButton != MouseButtonState.Pressed;
        if (shouldPassThrough == _clickThrough)
            return;
        SetExtendedStyle(source.Handle, shouldPassThrough);
        _clickThrough = shouldPassThrough;
    }

    private void SetExtendedStyle(IntPtr handle, bool transparent)
    {
        var style = GetWindowLongPtr(handle, GwlExstyle).ToInt64();
        var next = transparent ? style | WsExTransparent : style & ~WsExTransparent;
        SetWindowLongPtr(handle, GwlExstyle, new IntPtr(next));
    }

    private SolidColorBrush GetAccentBrush() =>
        TryParseAccent(_settings.AccentColor, out var color) ? new SolidColorBrush(color) : Brushes.MediumPurple;

    private static bool TryParseAccent(string value, out Color color)
    {
        try
        {
            color = (Color)ColorConverter.ConvertFromString(value)!;
            return true;
        }
        catch (FormatException)
        {
            color = Colors.MediumPurple;
            return false;
        }
    }

    private static Point GetCursorPosition()
    {
        GetCursorPos(out var point);
        return new Point(point.X, point.Y);
    }

    private void MenuButton_Click(object sender, RoutedEventArgs e)
    {
        EnsureWidgetMenu();
        _lockMenuItem!.IsChecked = _settings.IsLocked;
        _widgetMenu!.PlacementTarget = MenuButton;
        _widgetMenu.Placement = PlacementMode.Bottom;
        _widgetMenu.IsOpen = true;
    }

    private void EnsureWidgetMenu()
    {
        if (_widgetMenu is not null)
            return;

        var menu = new ContextMenu
        {
            Background = new SolidColorBrush(Color.FromArgb(248, 26, 29, 39)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6),
            HasDropShadow = true
        };
        var menuItemStyle = new Style(typeof(MenuItem));
        menuItemStyle.Setters.Add(new Setter(Control.ForegroundProperty, new SolidColorBrush(Color.FromRgb(235, 236, 242))));
        menuItemStyle.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        menuItemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 8, 24, 8)));
        menuItemStyle.Setters.Add(new Setter(Control.FontSizeProperty, 12d));
        menu.Resources.Add(typeof(MenuItem), menuItemStyle);

        var personalize = new MenuItem { Header = "Personalize…" };
        personalize.Click += SettingsButton_Click;

        _lockMenuItem = new MenuItem { Header = "Lock widget position", IsCheckable = true };
        _lockMenuItem.Click += LockMenuItem_Click;

        var resetPosition = new MenuItem { Header = "Reset position" };
        resetPosition.Click += ResetPosition_Click;

        var exit = new MenuItem { Header = "Exit Music Overlay" };
        exit.Click += CloseButton_Click;

        menu.Items.Add(personalize);
        menu.Items.Add(_lockMenuItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(resetPosition);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);
        _widgetMenu = menu;
        MenuButton.ContextMenu = menu;
    }

    private async void PreviousButton_Click(object sender, RoutedEventArgs e) => await RunControlAsync(_mediaService.SkipPreviousAsync);
    private async void PlayButton_Click(object sender, RoutedEventArgs e) => await RunControlAsync(_mediaService.TogglePlaybackAsync);
    private async void NextButton_Click(object sender, RoutedEventArgs e) => await RunControlAsync(_mediaService.SkipNextAsync);

    private async Task RunControlAsync(Func<Task> control)
    {
        try
        {
            await control();
            await RefreshTrackAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Playback control failed: {ex}");
            _track.Source = "Playback control unavailable";
        }
    }

    private void LockMenuItem_Click(object sender, RoutedEventArgs e)
    {
        _settings.IsLocked = _lockMenuItem?.IsChecked == true;
        ApplySettings();
        _settingsService.Save(_settings);
    }

    private void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        Left = 32;
        Top = 80;
        _settings.Left = Left;
        _settings.Top = Top;
        _settingsService.Save(_settings);
        _desktopHost.UpdatePosition(this);
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(_settings, _settingsService, ApplySettings)
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        window.ShowDialog();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Shell_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_settings.IsLocked && e.ButtonState == MouseButtonState.Pressed &&
            e.OriginalSource is not Button && e.OriginalSource is not Slider)
            DragMove();
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }
}
