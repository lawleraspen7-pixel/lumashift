using System.Windows;
using System.Windows.Input;
using NvidiaQuickSwapper.Services;
using MessageBox = System.Windows.MessageBox;

namespace NvidiaQuickSwapper.Dialogs;

public partial class HotkeyCaptureDialog : Window
{
    private ModifierKeys _modifiers;
    private Key _key;

    public HotkeyCaptureDialog()
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        Loaded += (_, _) => Focus();
    }

    public ModifierKeys Modifiers => _modifiers;
    public Key Key => _key;

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }

        _modifiers = Keyboard.Modifiers;
        _key = key;
        HotkeyTextBlock.Text = Format(_modifiers, _key);
        e.Handled = true;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_key == Key.None)
        {
            MessageBox.Show("Press a hotkey first.", "Set Hotkey", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private static string Format(ModifierKeys modifiers, Key key)
    {
        var parts = new List<string>();

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            parts.Add("Ctrl");
        }

        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            parts.Add("Alt");
        }

        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            parts.Add("Shift");
        }

        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            parts.Add("Win");
        }

        parts.Add(key.ToString());
        return string.Join("+", parts);
    }
}
