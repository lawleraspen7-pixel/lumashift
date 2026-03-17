using System.Windows;
using System.Windows.Input;
using NvidiaQuickSwapper.Models;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class SettingsDialog : Window
{
    private readonly AppPreferences _preferences;
    private (ModifierKeys Modifiers, Key Key)? _showHotkeySelection;
    private (ModifierKeys Modifiers, Key Key)? _hideHotkeySelection;

    public SettingsDialog(AppPreferences preferences, string showHotkeyText, string hideHotkeyText)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        _preferences = preferences;
        LaunchAtStartupCheckBox.IsChecked = preferences.LaunchAtWindowsSignIn;
        StartMinimizedCheckBox.IsChecked = preferences.StartMinimizedToTray;
        MinimizeToTrayCheckBox.IsChecked = preferences.MinimizeToTray;
        ShowHotkeyButton.Content = showHotkeyText;
        HideHotkeyButton.Content = hideHotkeyText;
    }

    public AppPreferences Preferences => new()
    {
        LaunchAtWindowsSignIn = LaunchAtStartupCheckBox.IsChecked == true,
        StartMinimizedToTray = StartMinimizedCheckBox.IsChecked == true,
        MinimizeToTray = MinimizeToTrayCheckBox.IsChecked == true,
        HasReviewedTrayPreferences = _preferences.HasReviewedTrayPreferences,
        HasReviewedQuickStart = _preferences.HasReviewedQuickStart
    };

    public (ModifierKeys Modifiers, Key Key)? ShowHotkeySelection => _showHotkeySelection;

    public (ModifierKeys Modifiers, Key Key)? HideHotkeySelection => _hideHotkeySelection;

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
        var dialog = new QuickStartDialog(isOnboardingMode: false)
        {
            Owner = this
        };

        dialog.ShowDialog();
    }

    private void ShowHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new HotkeyCaptureDialog
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        _showHotkeySelection = (dialog.Modifiers, dialog.Key);
        ShowHotkeyButton.Content = FormatHotkey(dialog.Modifiers, dialog.Key);
    }

    private void HideHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new HotkeyCaptureDialog
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        _hideHotkeySelection = (dialog.Modifiers, dialog.Key);
        HideHotkeyButton.Content = FormatHotkey(dialog.Modifiers, dialog.Key);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private static string FormatHotkey(ModifierKeys modifiers, Key key)
    {
        var segments = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            segments.Add("Ctrl");
        }

        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            segments.Add("Alt");
        }

        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            segments.Add("Shift");
        }

        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            segments.Add("Win");
        }

        segments.Add(key.ToString());
        return string.Join(" + ", segments);
    }
}
