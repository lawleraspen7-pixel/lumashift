using System.Windows;
using NvidiaQuickSwapper.Models;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class SettingsDialog : Window
{
    private readonly AppPreferences _preferences;

    public SettingsDialog(AppPreferences preferences)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        _preferences = preferences;
        LaunchAtStartupCheckBox.IsChecked = preferences.LaunchAtWindowsSignIn;
        StartMinimizedCheckBox.IsChecked = preferences.StartMinimizedToTray;
        MinimizeToTrayCheckBox.IsChecked = preferences.MinimizeToTray;
    }

    public AppPreferences Preferences => new()
    {
        LaunchAtWindowsSignIn = LaunchAtStartupCheckBox.IsChecked == true,
        StartMinimizedToTray = StartMinimizedCheckBox.IsChecked == true,
        MinimizeToTray = MinimizeToTrayCheckBox.IsChecked == true,
        HasReviewedTrayPreferences = _preferences.HasReviewedTrayPreferences,
        HasReviewedQuickStart = _preferences.HasReviewedQuickStart
    };

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void CompatibilityButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CompatibilityDialog
        {
            Owner = this
        };

        dialog.ShowDialog();
    }

    private void QuickStartButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new QuickStartDialog
        {
            Owner = this
        };

        dialog.ShowDialog();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
