namespace NvidiaQuickSwapper.Models;

public sealed class AppState
{
    public List<NvidiaPreset> Presets { get; set; } = [];
    public Guid? LastSelectedPresetId { get; set; }
    public HotkeyBinding ShowHotkey { get; set; } = new();
    public HotkeyBinding HideHotkey { get; set; } = new();
    public AppPreferences Preferences { get; set; } = new();
}
