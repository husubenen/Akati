namespace RadialWheel.Models;

public sealed class WheelConfig
{
    public string Hotkey { get; set; } = "CapsLock";
    public int LongPressDurationMs { get; set; } = 300;
    public int WheelRadius { get; set; } = 180;
    public int IconSize { get; set; } = 32;
    public List<string> WheelTitles { get; set; } = new() { "Main", "Work", "Play", "Tools" };
    public List<WheelItem> Items { get; set; } = new();
    public List<string> ExcludedProcesses { get; set; } = new();
}
