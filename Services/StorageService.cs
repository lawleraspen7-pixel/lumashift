using System.IO;
using System.Text.Json;
using NvidiaQuickSwapper.Models;

namespace NvidiaQuickSwapper.Services;

public sealed class StorageService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly AppLogger _logger;
    private readonly string _stateFilePath;

    public StorageService()
    {
        _logger = AppLogger.Instance;
        var appDirectory = ResolveAppDirectory();
        Directory.CreateDirectory(appDirectory);
        _stateFilePath = Path.Combine(appDirectory, "state.json");
    }

    public AppState Load()
    {
        if (!File.Exists(_stateFilePath))
        {
            return CreateDefaultState();
        }

        try
        {
            var json = File.ReadAllText(_stateFilePath);
            return JsonSerializer.Deserialize<AppState>(json, SerializerOptions) ?? CreateDefaultState();
        }
        catch (Exception ex)
        {
            _logger.Error("Loading saved app state failed. Falling back to default state.", ex);
            return CreateDefaultState();
        }
    }

    public void Save(AppState state)
    {
        try
        {
            var json = JsonSerializer.Serialize(state, SerializerOptions);
            File.WriteAllText(_stateFilePath, json);
        }
        catch (Exception ex)
        {
            _logger.Error("Saving app state failed.", ex);
            throw;
        }
    }

    private static AppState CreateDefaultState()
    {
        var starterPreset = new NvidiaPreset
        {
            Name = "Stella Montis - Dark",
            GameName = "Stella Montis",
            Scenario = "Dark areas",
            Notes = "Based on your current preferred night visibility setup.",
            Brightness = 50,
            Contrast = 50,
            Gamma = 1.39,
            DigitalVibrance = 80,
            Hue = 0
        };

        return new AppState
        {
            Presets = [starterPreset],
            LastSelectedPresetId = starterPreset.Id
        };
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
