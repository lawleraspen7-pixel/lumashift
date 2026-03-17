using System.Text.Json.Serialization;

namespace NvidiaQuickSwapper.Models;

public sealed class NvidiaPreset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New preset";
    public string GameName { get; set; } = string.Empty;
    public string Scenario { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public int Brightness { get; set; } = 50;
    public int Contrast { get; set; } = 50;
    public double Gamma { get; set; } = 1.00;
    public int DigitalVibrance { get; set; } = 50;
    public int Exposure { get; set; }
    public int BlackPoint { get; set; }
    public int WhitePoint { get; set; } = 100;
    public int Hue { get; set; }
    public int Warmth { get; set; }
    public int Grayscale { get; set; }
    public int BlueReduction { get; set; }
    public string DisplayName { get; set; } = "Primary display";
    public bool RestoreOnExit { get; set; } = true;

    [JsonIgnore]
    public string Subtitle =>
        string.IsNullOrWhiteSpace(GameName) && string.IsNullOrWhiteSpace(Scenario)
            ? "General"
            : $"{GameName}{(string.IsNullOrWhiteSpace(Scenario) ? string.Empty : $" / {Scenario}")}";

    public NvidiaPreset Clone()
    {
        return (NvidiaPreset)MemberwiseClone();
    }
}
