using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class PresetNameDialog : Window
{
    public PresetNameDialog(string initialValue)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        PresetNameTextBox.Text = initialValue;
        Loaded += OnLoaded;
    }

    public string PresetName => PresetNameTextBox.Text.Trim();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            Activate();
            PresetNameTextBox.Focus();
            Keyboard.Focus(PresetNameTextBox);
            PresetNameTextBox.CaretIndex = PresetNameTextBox.Text.Length;
            PresetNameTextBox.SelectAll();
        }, DispatcherPriority.Input);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PresetName))
        {
            var dialog = new ErrorDialog(
                "Name required",
                "Enter a name before you save this display look.",
                string.Empty)
            {
                Owner = this
            };

            dialog.ShowDialog();
            return;
        }

        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
