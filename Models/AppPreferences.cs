namespace NvidiaQuickSwapper.Models;

public sealed class AppPreferences
{
    public bool LaunchAtWindowsSignIn { get; set; }
    public bool StartMinimizedToTray { get; set; }
    public bool MinimizeToTray { get; set; }
    public bool HasReviewedTrayPreferences { get; set; }
    public bool HasReviewedQuickStart { get; set; }
}
