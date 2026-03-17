using System.Windows;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class ConfirmationDialog : Window
{
    public ConfirmationDialog(string title, string message, string primaryText)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        TitleTextBlock.Text = title;
        MessageTextBlock.Text = message;
        PrimaryButton.Content = primaryText;
    }

    private void PrimaryButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void SecondaryButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
