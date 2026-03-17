using System.IO;
using System.Text;

namespace NvidiaQuickSwapper.Services;

public sealed class AppLogger
{
    private static readonly Lazy<AppLogger> LazyInstance = new(() => new AppLogger());
    private readonly object _syncRoot = new();

    private AppLogger()
    {
        var appDirectory = ResolveAppDirectory();
        LogDirectory = Path.Combine(appDirectory, "Logs");
        Directory.CreateDirectory(LogDirectory);
        LogFilePath = Path.Combine(LogDirectory, "app.log");
    }

    public static AppLogger Instance => LazyInstance.Value;

    public string LogDirectory { get; }

    public string LogFilePath { get; }

    public void Info(string message)
    {
        Write("INFO", message, null);
    }

    public void Warning(string message)
    {
        Write("WARN", message, null);
    }

    public void Error(string message, Exception? exception = null)
    {
        Write("ERROR", message, exception);
    }

    private void Write(string level, string message, Exception? exception)
    {
        var builder = new StringBuilder();
        builder.Append('[')
            .Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"))
            .Append("] [")
            .Append(level)
            .Append("] ")
            .AppendLine(message);

        if (exception is not null)
        {
            builder.AppendLine(exception.ToString());
        }

        lock (_syncRoot)
        {
            File.AppendAllText(LogFilePath, builder.ToString());
        }
    }

    private static string ResolveAppDirectory()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var currentDirectory = Path.Combine(localAppData, "LumaShift");
        var legacyDirectory = Path.Combine(localAppData, "NvidiaQuickSwapper");

        if (!Directory.Exists(currentDirectory) && Directory.Exists(legacyDirectory))
        {
            return legacyDirectory;
        }

        return currentDirectory;
    }
}
