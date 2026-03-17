using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class QuickStartDialog : Window
{
    public QuickStartDialog()
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
    }

    public bool DontShowAgain => DontShowAgainCheckBox.IsChecked == true;

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void MonitorTestLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = e.Uri.AbsoluteUri,
            UseShellExecute = true
        });

        e.Handled = true;
    }
}
