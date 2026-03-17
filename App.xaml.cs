using System.Windows;
using System.Windows.Threading;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper;

public partial class App : System.Windows.Application
{
    private readonly AppLogger _logger = AppLogger.Instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnTaskSchedulerUnobservedTaskException;
        _logger.Info("Application startup.");
        base.OnStartup(e);

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
        Dispatcher.BeginInvoke(mainWindow.HandleStartupPresentation, DispatcherPriority.ContextIdle);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger.Info($"Application exit with code {e.ApplicationExitCode}.");
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        _logger.Error("Unhandled UI exception.", e.Exception);
        var mainWindow = Current?.MainWindow;
        new ErrorReporter(_logger).ShowUnhandled(mainWindow, "Unexpected app error", e.Exception);

        e.Handled = true;
    }

    private void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        _logger.Error("Unhandled app-domain exception.", e.ExceptionObject as Exception);
    }

    private void OnTaskSchedulerUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger.Error("Unobserved task exception.", e.Exception);
        e.SetObserved();
    }
}
