using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class QuickStartDialog : Window
{
    public QuickStartDialog(bool isOnboardingMode)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        if (isOnboardingMode)
        {
            TitleTextBlock.Text = "Before you start";
            IntroTextBlock.Text = "LumaShift is built for quick display tuning on top of a clean baseline.";
            DontShowAgainCheckBox.Visibility = Visibility.Visible;
            ReopenLaterTextBlock.Visibility = Visibility.Visible;
        }
        else
        {
            Title = "Display help";
            TitleTextBlock.Text = "Display help";
            IntroTextBlock.Text = "Reference notes for how LumaShift behaves and when to use its recovery tools.";
            DontShowAgainCheckBox.Visibility = Visibility.Collapsed;
            ReopenLaterTextBlock.Visibility = Visibility.Collapsed;
        }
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
