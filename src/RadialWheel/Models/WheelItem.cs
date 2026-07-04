namespace RadialWheel.Models;

public sealed class WheelItem
{
    public string Name { get; set; } = "";
    public string ExecutablePath { get; set; } = "";
    public string? IconPath { get; set; }
    public string? Arguments { get; set; }
    public bool Enabled { get; set; } = true;
    public int Order { get; set; }
    public int Group { get; set; }       // 0-3, which wheel
    public string Color { get; set; } = "#60A5FA";
}
