using System.Windows;
using NvidiaQuickSwapper.Dialogs;

namespace NvidiaQuickSwapper.Services;

public sealed class ErrorReporter
{
    private readonly AppLogger _logger;

    public ErrorReporter(AppLogger logger)
    {
        _logger = logger;
    }

    public void ShowOperationFailure(Window? owner, string title, string message, Exception? exception = null)
    {
        _logger.Error($"{title}: {message}", exception);

        var dialog = new ErrorDialog(title, message, _logger.LogFilePath);

        // WPF throws if Owner is assigned before the owner window has ever been shown.
        if (owner is not null && owner.IsLoaded)
        {
            dialog.Owner = owner;
        }

        dialog.ShowDialog();
    }

    public void ShowUnhandled(Window? owner, string title, Exception exception)
    {
        const string message = "Something went wrong. The details were saved to the app log so the issue can be diagnosed.";
        ShowOperationFailure(owner, title, message, exception);
    }
}
