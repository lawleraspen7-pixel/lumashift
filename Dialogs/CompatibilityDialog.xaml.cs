using System.Windows;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class CompatibilityDialog : Window
{
    public CompatibilityDialog()
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
