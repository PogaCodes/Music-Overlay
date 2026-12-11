using System.Windows;
using System.Windows.Controls;
using MusicOverlay.Models;
using MusicOverlay.Services;

namespace MusicOverlay;

public partial class SettingsWindow : Window
{
    private readonly OverlaySettings _settings;
    private readonly SettingsService _settingsService;
    private readonly Action _applySettings;
    private bool _initialized;

    public SettingsWindow(OverlaySettings settings, SettingsService settingsService, Action applySettings)
    {
        InitializeComponent();
        _settings = settings;
        _settingsService = settingsService;
        _applySettings = applySettings;
        SizeSlider.Value = settings.Width;
        OpacitySlider.Value = settings.Opacity;
        RadiusSlider.Value = settings.CornerRadius;
        CompactCheckBox.IsChecked = settings.IsCompact;
        ArtworkTopCheckBox.IsChecked = settings.ArtworkOnTop;
        ControlsCheckBox.IsChecked = settings.ShowControls;
        UpdateReadouts();
        _initialized = true;
    }

    private void Settings_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_initialized)
            return;
        _settings.Width = SizeSlider.Value;
        _settings.Opacity = OpacitySlider.Value;
        _settings.CornerRadius = RadiusSlider.Value;
        UpdateReadouts();
        SaveAndApply();
    }

    private void OptionChanged(object sender, RoutedEventArgs e)
    {
        if (!_initialized)
            return;
        _settings.IsCompact = CompactCheckBox.IsChecked == true;
        _settings.ArtworkOnTop = ArtworkTopCheckBox.IsChecked == true;
        _settings.ShowControls = ControlsCheckBox.IsChecked == true;
        SaveAndApply();
    }

    private void AccentButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string color })
            return;
        _settings.AccentColor = color;
        SaveAndApply();
    }

    private void UpdateReadouts()
    {
        SizeValue.Text = $"{(int)SizeSlider.Value}px";
        OpacityValue.Text = $"{(int)(OpacitySlider.Value * 100)}%";
        RadiusValue.Text = $"{(int)RadiusSlider.Value}px";
    }

    private void SaveAndApply()
    {
        _settingsService.Save(_settings);
        _applySettings();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
