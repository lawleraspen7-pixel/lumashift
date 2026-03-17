using System.Windows;
using NvidiaQuickSwapper.Models;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class PresetPickerDialog : Window
{
    public PresetPickerDialog(IReadOnlyList<NvidiaPreset> presets)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        PresetListBox.ItemsSource = presets;
        PresetListBox.SelectedIndex = 0;
    }

    public NvidiaPreset? SelectedPreset => PresetListBox.SelectedItem as NvidiaPreset;

    private void LoadButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPreset is null)
        {
            var dialog = new ErrorDialog(
                "Choose a look first",
                "Pick one saved display look before you load it.",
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
