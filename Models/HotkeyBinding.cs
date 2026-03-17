namespace NvidiaQuickSwapper.Models;

public sealed class HotkeyBinding
{
    public int Key { get; set; }
    public int Modifiers { get; set; }

    public bool IsConfigured => Key != 0;
}
