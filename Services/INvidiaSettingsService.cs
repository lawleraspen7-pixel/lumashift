using NvidiaQuickSwapper.Models;

namespace NvidiaQuickSwapper.Services;

public interface INvidiaSettingsService
{
    Task<ApplyPresetResult> ApplyPresetAsync(NvidiaPreset preset, CancellationToken cancellationToken = default);
    Task<ApplyPresetResult> RestorePreviousAsync(CancellationToken cancellationToken = default);
    Task<ApplyPresetResult> RestoreDefaultAsync(CancellationToken cancellationToken = default);
}
