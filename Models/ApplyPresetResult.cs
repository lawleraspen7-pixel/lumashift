namespace NvidiaQuickSwapper.Models;

public sealed class ApplyPresetResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public bool IsPrototypeMode { get; init; }
}
