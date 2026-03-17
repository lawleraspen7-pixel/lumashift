using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using System.Text.Json;
using NvidiaQuickSwapper.Infrastructure;
using NvidiaQuickSwapper.Models;
using NvidiaQuickSwapper.Services;

namespace NvidiaQuickSwapper.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly StorageService _storageService;
    private readonly INvidiaSettingsService _nvidiaSettingsService;
    private readonly StartupRegistrationService _startupRegistrationService;
    private readonly AppState _state;

    private Guid? _loadedPresetId;
    private string _loadedPresetName = "Unsaved";
    private string _statusMessage = "Adjust the sliders, then save or load a display look.";
    private bool _isPrototypeMode;
    private int _brightness = 50;
    private int _contrast = 50;
    private double _gamma = 1.0;
    private int _digitalVibrance = 50;
    private int _exposure;
    private int _blackPoint;
    private int _whitePoint = 100;
    private int _hue;
    private int _warmth;
    private int _grayscale;
    private int _blueReduction;
    private HotkeyBinding _showHotkey = new();
    private HotkeyBinding _hideHotkey = new();
    private AppPreferences _preferences = new();

    public MainViewModel(
        StorageService storageService,
        INvidiaSettingsService nvidiaSettingsService,
        StartupRegistrationService startupRegistrationService)
    {
        _storageService = storageService;
        _nvidiaSettingsService = nvidiaSettingsService;
        _startupRegistrationService = startupRegistrationService;
        _state = _storageService.Load();
        SavedPresets = [];
        LoadState();
    }

    public ObservableCollection<NvidiaPreset> SavedPresets { get; }

    public int Brightness
    {
        get => _brightness;
        set => SetProperty(ref _brightness, value);
    }

    public int Contrast
    {
        get => _contrast;
        set => SetProperty(ref _contrast, value);
    }

    public double Gamma
    {
        get => _gamma;
        set => SetProperty(ref _gamma, Math.Round(value, 2));
    }

    public int DigitalVibrance
    {
        get => _digitalVibrance;
        set => SetProperty(ref _digitalVibrance, value);
    }

    public int Exposure
    {
        get => _exposure;
        set => SetProperty(ref _exposure, value);
    }

    public int BlackPoint
    {
        get => _blackPoint;
        set => SetProperty(ref _blackPoint, value);
    }

    public int WhitePoint
    {
        get => _whitePoint;
        set => SetProperty(ref _whitePoint, value);
    }

    public int Hue
    {
        get => _hue;
        set => SetProperty(ref _hue, value);
    }

    public int Warmth
    {
        get => _warmth;
        set => SetProperty(ref _warmth, value);
    }

    public int Grayscale
    {
        get => _grayscale;
        set => SetProperty(ref _grayscale, value);
    }

    public int BlueReduction
    {
        get => _blueReduction;
        set => SetProperty(ref _blueReduction, value);
    }

    public string LoadedPresetName
    {
        get => _loadedPresetName;
        private set => SetProperty(ref _loadedPresetName, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsPrototypeMode
    {
        get => _isPrototypeMode;
        private set
        {
            if (!SetProperty(ref _isPrototypeMode, value))
            {
                return;
            }

            OnPropertyChanged(nameof(DriverBridgeStatusText));
        }
    }

    public string DriverBridgeStatusText => IsPrototypeMode ? "Partial" : "System-wide";
    public bool HasLoadedPreset => _loadedPresetId.HasValue;
    public string ShowHotkeyText => FormatHotkey(_showHotkey, "Set show");
    public string HideHotkeyText => FormatHotkey(_hideHotkey, "Set hide");
    public string DefaultPresetSummary => "Default values: brightness 50, contrast 50, gamma 1.00, vibrance 50, exposure 0, black point 0, white point 100.";
    public bool StartMinimizedToTray => _preferences.StartMinimizedToTray;
    public bool MinimizeToTray => _preferences.MinimizeToTray;
    public bool ShouldShowQuickStart => !_preferences.HasReviewedQuickStart;

    public IReadOnlyList<NvidiaPreset> GetSavedPresets()
    {
        return SavedPresets;
    }

    public HotkeyBinding GetShowHotkey() => CloneHotkey(_showHotkey);

    public HotkeyBinding GetHideHotkey() => CloneHotkey(_hideHotkey);

    public AppPreferences GetPreferences()
    {
        return new AppPreferences
        {
            LaunchAtWindowsSignIn = _preferences.LaunchAtWindowsSignIn,
            StartMinimizedToTray = _preferences.StartMinimizedToTray,
            MinimizeToTray = _preferences.MinimizeToTray,
            HasReviewedTrayPreferences = _preferences.HasReviewedTrayPreferences,
            HasReviewedQuickStart = _preferences.HasReviewedQuickStart
        };
    }

    public void SetPreferences(AppPreferences preferences)
    {
        _preferences = preferences;
        _startupRegistrationService.SetEnabled(preferences.LaunchAtWindowsSignIn);
        PersistState();
        OnPropertyChanged(nameof(StartMinimizedToTray));
        OnPropertyChanged(nameof(MinimizeToTray));
        StatusMessage = "Saved settings.";
    }

    public void MarkQuickStartReviewed()
    {
        if (_preferences.HasReviewedQuickStart)
        {
            return;
        }

        _preferences.HasReviewedQuickStart = true;
        PersistState();
    }

    public void SetShowHotkey(ModifierKeys modifiers, Key key)
    {
        _showHotkey = new HotkeyBinding
        {
            Key = KeyInterop.VirtualKeyFromKey(key),
            Modifiers = (int)modifiers
        };

        PersistHotkeys();
        OnPropertyChanged(nameof(ShowHotkeyText));
    }

    public void SetHideHotkey(ModifierKeys modifiers, Key key)
    {
        _hideHotkey = new HotkeyBinding
        {
            Key = KeyInterop.VirtualKeyFromKey(key),
            Modifiers = (int)modifiers
        };

        PersistHotkeys();
        OnPropertyChanged(nameof(HideHotkeyText));
    }

    public async Task<ApplyPresetResult> LoadPresetAsync(Guid presetId, CancellationToken cancellationToken = default)
    {
        var preset = FindPreset(presetId);
        if (preset is null)
        {
            var missing = new ApplyPresetResult
            {
                Success = false,
                Message = "That display look could not be found.",
                IsPrototypeMode = IsPrototypeMode
            };

            StatusMessage = missing.Message;
            return missing;
        }

        SetCurrentValues(preset);
        _loadedPresetId = preset.Id;
        LoadedPresetName = preset.Name;
        OnPropertyChanged(nameof(HasLoadedPreset));

        StatusMessage = $"Applying '{preset.Name}'...";
        var result = await _nvidiaSettingsService.ApplyPresetAsync(BuildPresetFromCurrent(preset.Name), cancellationToken);
        IsPrototypeMode = result.IsPrototypeMode;
        StatusMessage = result.Message;
        return result;
    }

    public async Task<ApplyPresetResult> ApplyCurrentAsync(CancellationToken cancellationToken = default)
    {
        var name = HasLoadedPreset ? LoadedPresetName : "Current look";
        StatusMessage = $"Applying '{name}'...";
        var result = await _nvidiaSettingsService.ApplyPresetAsync(BuildPresetFromCurrent(name), cancellationToken);
        IsPrototypeMode = result.IsPrototypeMode;
        StatusMessage = result.Message;
        return result;
    }

    public SavePresetOutcome SavePreset(string name, bool overwriteLoadedPreset)
    {
        var normalizedName = name.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return new SavePresetOutcome(false, "Display look name cannot be empty.");
        }

        NvidiaPreset preset;

        if (overwriteLoadedPreset && _loadedPresetId.HasValue)
        {
            preset = FindPreset(_loadedPresetId.Value) ?? BuildPresetFromCurrent(normalizedName);
            preset.Name = normalizedName;
            CopyCurrentValuesInto(preset);
        }
        else
        {
            preset = BuildPresetFromCurrent(normalizedName);
            SavedPresets.Add(preset);
        }

        PersistState(preset.Id);

        _loadedPresetId = preset.Id;
        LoadedPresetName = preset.Name;
        OnPropertyChanged(nameof(HasLoadedPreset));
        StatusMessage = overwriteLoadedPreset
            ? $"Overwrote '{preset.Name}'."
            : $"Saved '{preset.Name}'.";

        return new SavePresetOutcome(true, StatusMessage);
    }

    public SavePresetOutcome RenamePreset(Guid presetId, string newName)
    {
        var preset = FindPreset(presetId);
        if (preset is null)
        {
            return new SavePresetOutcome(false, "That display look could not be found.");
        }

        var normalizedName = newName.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return new SavePresetOutcome(false, "Display look name cannot be empty.");
        }

        preset.Name = normalizedName;
        PersistState();
        LoadedPresetName = _loadedPresetId == presetId ? normalizedName : LoadedPresetName;
        StatusMessage = $"Renamed display look to '{normalizedName}'.";
        return new SavePresetOutcome(true, StatusMessage);
    }

    public SavePresetOutcome DeletePreset(Guid presetId)
    {
        var preset = FindPreset(presetId);
        if (preset is null)
        {
            return new SavePresetOutcome(false, "That display look could not be found.");
        }

        SavedPresets.Remove(preset);

        if (_loadedPresetId == presetId)
        {
            var fallback = SavedPresets.FirstOrDefault();
            if (fallback is null)
            {
                _loadedPresetId = null;
                LoadedPresetName = "Unsaved";
            }
            else
            {
                _loadedPresetId = fallback.Id;
                LoadedPresetName = fallback.Name;
                SetCurrentValues(fallback);
            }

            OnPropertyChanged(nameof(HasLoadedPreset));
        }

        PersistState();
        StatusMessage = $"Deleted '{preset.Name}'.";
        return new SavePresetOutcome(true, StatusMessage);
    }

    public SavePresetOutcome DuplicatePreset(Guid presetId)
    {
        var preset = FindPreset(presetId);
        if (preset is null)
        {
            return new SavePresetOutcome(false, "That display look could not be found.");
        }

        var duplicate = preset.Clone();
        duplicate.Id = Guid.NewGuid();
        duplicate.Name = $"{preset.Name} Copy";
        SavedPresets.Add(duplicate);
        PersistState();
        StatusMessage = $"Duplicated '{preset.Name}'.";
        return new SavePresetOutcome(true, StatusMessage);
    }

    public SavePresetOutcome ExportPreset(Guid presetId, string filePath)
    {
        var preset = FindPreset(presetId);
        if (preset is null)
        {
            return new SavePresetOutcome(false, "That display look could not be found.");
        }

        var json = JsonSerializer.Serialize(preset, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(filePath, json);
        StatusMessage = $"Exported '{preset.Name}'.";
        return new SavePresetOutcome(true, StatusMessage);
    }

    public SavePresetOutcome ImportPreset(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var preset = JsonSerializer.Deserialize<NvidiaPreset>(json);
        if (preset is null)
        {
            return new SavePresetOutcome(false, "That file did not contain a valid display look.");
        }

        preset.Id = Guid.NewGuid();
        if (string.IsNullOrWhiteSpace(preset.Name))
        {
            preset.Name = "Imported look";
        }

        SavedPresets.Add(preset);
        PersistState();
        StatusMessage = $"Imported '{preset.Name}'.";
        return new SavePresetOutcome(true, StatusMessage);
    }

    public void ResetEditorToAppDefaults()
    {
        Brightness = 50;
        Contrast = 50;
        Gamma = 1.00;
        DigitalVibrance = 50;
        Exposure = 0;
        BlackPoint = 0;
        WhitePoint = 100;
        Hue = 0;
        Warmth = 0;
        Grayscale = 0;
        BlueReduction = 0;
        _loadedPresetId = null;
        LoadedPresetName = "Unsaved";
        OnPropertyChanged(nameof(HasLoadedPreset));
        StatusMessage = "Reset the editor values to app defaults.";
    }

    public async Task<ApplyPresetResult> RestorePreviousLookAsync(CancellationToken cancellationToken = default)
    {
        var result = await _nvidiaSettingsService.RestorePreviousAsync(cancellationToken);
        IsPrototypeMode = result.IsPrototypeMode;
        StatusMessage = result.Message;
        return result;
    }

    public async Task<ApplyPresetResult> RestoreDefaultLookAsync(CancellationToken cancellationToken = default)
    {
        var result = await _nvidiaSettingsService.RestoreDefaultAsync(cancellationToken);
        if (result.Success)
        {
            Brightness = 50;
            Contrast = 50;
            Gamma = 1.00;
            DigitalVibrance = 50;
            Exposure = 0;
            BlackPoint = 0;
            WhitePoint = 100;
            Hue = 0;
            Warmth = 0;
            Grayscale = 0;
            BlueReduction = 0;
            _loadedPresetId = null;
            LoadedPresetName = "Unsaved";
            OnPropertyChanged(nameof(HasLoadedPreset));
        }

        IsPrototypeMode = result.IsPrototypeMode;
        StatusMessage = result.Message;
        return result;
    }

    private void LoadState()
    {
        SavedPresets.Clear();
        foreach (var preset in _state.Presets)
        {
            SavedPresets.Add(preset);
        }

        _showHotkey = CloneHotkey(_state.ShowHotkey);
        _hideHotkey = CloneHotkey(_state.HideHotkey);
        _preferences = _state.Preferences ?? new AppPreferences();
        var migratedTrayPreferences = false;
        if (!_preferences.HasReviewedTrayPreferences)
        {
            _preferences.MinimizeToTray = false;
            _preferences.HasReviewedTrayPreferences = true;
            migratedTrayPreferences = true;
        }

        _preferences.LaunchAtWindowsSignIn = _startupRegistrationService.IsEnabled();
        OnPropertyChanged(nameof(ShowHotkeyText));
        OnPropertyChanged(nameof(HideHotkeyText));
        OnPropertyChanged(nameof(StartMinimizedToTray));
        OnPropertyChanged(nameof(MinimizeToTray));

        if (migratedTrayPreferences)
        {
            PersistState();
        }

        var initialPreset = FindPreset(_state.LastSelectedPresetId) ?? SavedPresets.FirstOrDefault();
        if (initialPreset is null)
        {
            LoadedPresetName = "Unsaved";
            return;
        }

        SetCurrentValues(initialPreset);
        _loadedPresetId = initialPreset.Id;
        LoadedPresetName = initialPreset.Name;
        OnPropertyChanged(nameof(HasLoadedPreset));
    }

    private NvidiaPreset BuildPresetFromCurrent(string name)
    {
        return new NvidiaPreset
        {
            Id = _loadedPresetId ?? Guid.NewGuid(),
            Name = name,
            Brightness = Brightness,
            Contrast = Contrast,
            Gamma = Gamma,
            DigitalVibrance = DigitalVibrance,
            Exposure = Exposure,
            BlackPoint = BlackPoint,
            WhitePoint = WhitePoint,
            Hue = Hue,
            Warmth = Warmth,
            Grayscale = Grayscale,
            BlueReduction = BlueReduction
        };
    }

    private void CopyCurrentValuesInto(NvidiaPreset preset)
    {
        preset.Brightness = Brightness;
        preset.Contrast = Contrast;
        preset.Gamma = Gamma;
        preset.DigitalVibrance = DigitalVibrance;
        preset.Exposure = Exposure;
        preset.BlackPoint = BlackPoint;
        preset.WhitePoint = WhitePoint;
        preset.Hue = Hue;
        preset.Warmth = Warmth;
        preset.Grayscale = Grayscale;
        preset.BlueReduction = BlueReduction;
    }

    private void SetCurrentValues(NvidiaPreset preset)
    {
        Brightness = preset.Brightness;
        Contrast = preset.Contrast;
        Gamma = preset.Gamma;
        DigitalVibrance = preset.DigitalVibrance;
        Exposure = preset.Exposure;
        BlackPoint = preset.BlackPoint;
        WhitePoint = preset.WhitePoint;
        Hue = preset.Hue;
        Warmth = preset.Warmth;
        Grayscale = preset.Grayscale;
        BlueReduction = preset.BlueReduction;
    }

    private NvidiaPreset? FindPreset(Guid? presetId)
    {
        if (!presetId.HasValue)
        {
            return null;
        }

        return SavedPresets.FirstOrDefault(p => p.Id == presetId.Value);
    }

    private void SyncCollectionIntoState()
    {
        _state.Presets.Clear();
        foreach (var preset in SavedPresets)
        {
            _state.Presets.Add(preset.Clone());
        }
    }

    private void PersistHotkeys()
    {
        PersistState(_loadedPresetId);
    }

    private void PersistState(Guid? lastSelectedPresetId = null)
    {
        SyncCollectionIntoState();
        _state.LastSelectedPresetId = lastSelectedPresetId ?? _loadedPresetId;
        _state.ShowHotkey = CloneHotkey(_showHotkey);
        _state.HideHotkey = CloneHotkey(_hideHotkey);
        _state.Preferences = GetPreferences();
        _storageService.Save(_state);
    }

    private static HotkeyBinding CloneHotkey(HotkeyBinding? source)
    {
        return new HotkeyBinding
        {
            Key = source?.Key ?? 0,
            Modifiers = source?.Modifiers ?? 0
        };
    }

    private static string FormatHotkey(HotkeyBinding binding, string fallback)
    {
        if (!binding.IsConfigured)
        {
            return fallback;
        }

        var parts = new List<string>();
        var modifiers = (ModifierKeys)binding.Modifiers;

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            parts.Add("Ctrl");
        }

        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            parts.Add("Alt");
        }

        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            parts.Add("Shift");
        }

        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            parts.Add("Win");
        }

        parts.Add(KeyInterop.KeyFromVirtualKey(binding.Key).ToString());
        return string.Join("+", parts);
    }
}

public readonly record struct SavePresetOutcome(bool Success, string Message);
