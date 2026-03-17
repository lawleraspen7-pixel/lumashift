using Microsoft.Win32;

namespace NvidiaQuickSwapper.Services;

public sealed class StartupRegistrationService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LumaShift";
    private const string LegacyValueName = "NvidiaQuickSwapper";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
        return HasConfiguredValue(key, ValueName) || HasConfiguredValue(key, LegacyValueName);
    }

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
        if (key is null)
        {
            return;
        }

        if (!enabled)
        {
            key.DeleteValue(ValueName, false);
            key.DeleteValue(LegacyValueName, false);
            return;
        }

        var exePath = Environment.ProcessPath ?? string.Empty;
        if (string.IsNullOrWhiteSpace(exePath))
        {
            return;
        }

        key.DeleteValue(LegacyValueName, false);
        key.SetValue(ValueName, $"\"{exePath}\"");
    }

    private static bool HasConfiguredValue(RegistryKey? key, string valueName)
    {
        return key?.GetValue(valueName) is string existing && !string.IsNullOrWhiteSpace(existing);
    }
}
