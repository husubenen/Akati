using System.Text.Json;
using RadialWheel.Models;

namespace RadialWheel.Services;

public sealed class ConfigService
{
    private static readonly string ConfigDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadialWheel");
    private static readonly string ConfigPath = Path.Combine(ConfigDir, "shortcuts.json");

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public WheelConfig Load()
    {
        try
        {
            if (!File.Exists(ConfigPath)) return CreateDefault();
            var json = File.ReadAllText(ConfigPath);
            return JsonSerializer.Deserialize<WheelConfig>(json, _jsonOptions) ?? CreateDefault();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[RadialWheel] Config load failed: {ex.Message}");
            return CreateDefault();
        }
    }

    public void Save(WheelConfig config)
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            var json = JsonSerializer.Serialize(config, _jsonOptions);
            var tempPath = ConfigPath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, ConfigPath, overwrite: true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[RadialWheel] Config save failed: {ex.Message}");
        }
    }

    private static WheelConfig CreateDefault()
    {
        return new WheelConfig
        {
            WheelTitles = new List<string> { "Main", "Work", "Play", "Tools" },
            ExcludedProcesses = new List<string>
            {
                "cs2", "csgo", "valorant", "league of legends", "dota2", "r5apex",
                "overwatch", "fortnite", "pubg", "warzone", "minecraft", "gta5",
                "rainbowsix", "elden ring", "cyberpunk2077",
                "vlc", "mpc-hc", "potplayer", "plex", "kodi",
                "powerpnt", "vmware", "virtualbox",
            },
            Items = new List<WheelItem>
            {
                // Main wheel (0)
                new() { Name = "Files", ExecutablePath = "explorer.exe", Group = 0, Color = "#60A5FA" },
                new() { Name = "Terminal", ExecutablePath = "wt.exe", Group = 0, Color = "#4ADE80" },
                new() { Name = "Screenshot", ExecutablePath = "builtin://screenshot", Group = 0, Color = "#FACC15" },
                new() { Name = "Boss Key", ExecutablePath = "builtin://boss-key", Group = 0, Color = "#F472B6" },
                // Work wheel (1)
                new() { Name = "VS Code", ExecutablePath = "code", Group = 1, Color = "#38BDF8" },
                new() { Name = "Notepad", ExecutablePath = "notepad.exe", Group = 1, Color = "#FB923C" },
                new() { Name = "Calculator", ExecutablePath = "calc.exe", Group = 1, Color = "#34D399" },
                new() { Name = "Snipping Tool", ExecutablePath = "SnippingTool.exe", Group = 1, Color = "#C084FC" },
                // Play wheel (2)
                new() { Name = "Steam", ExecutablePath = "steam://", Group = 2, Color = "#60A5FA" },
                new() { Name = "Xbox", ExecutablePath = "xbox://", Group = 2, Color = "#4ADE80" },
                new() { Name = "Spotify", ExecutablePath = "spotify:", Group = 2, Color = "#FACC15" },
                // Tools wheel (3)
                new() { Name = "Always on Top", ExecutablePath = "builtin://always-on-top", Group = 3, Color = "#F472B6" },
                new() { Name = "Color Picker", ExecutablePath = "builtin://color-picker", Group = 3, Color = "#C084FC" },
                new() { Name = "Sleep Timer", ExecutablePath = "builtin://sleep-timer", Group = 3, Color = "#38BDF8" },
                new() { Name = "Quick Timer", ExecutablePath = "builtin://timer", Group = 3, Color = "#60A5FA" },
                new() { Name = "Clipboard", ExecutablePath = "builtin://clipboard-history", Group = 3, Color = "#4ADE80" },
            }
        };
    }
}
