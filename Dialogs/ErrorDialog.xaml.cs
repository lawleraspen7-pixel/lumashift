using System.Diagnostics;
using System.IO;
using System.Windows;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.Dialogs;

public partial class ErrorDialog : Window
{
    private readonly string _logFilePath;

    public ErrorDialog(string title, string message, string logFilePath)
    {
        InitializeComponent();
        WindowAppearanceService.ApplyDarkTitleBar(this);
        _logFilePath = logFilePath;
        Title = title;
        TitleTextBlock.Text = title;
        MessageTextBlock.Text = message;
        LogPathTextBlock.Text = string.IsNullOrWhiteSpace(logFilePath) ? "No log path was attached to this message." : logFilePath;
    }

    private void OpenLogButton_Click(object sender, RoutedEventArgs e)
    {
        var directory = Path.GetDirectoryName(_logFilePath);
        if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = directory,
                UseShellExecute = true
            });
        }

        DialogResult = true;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
