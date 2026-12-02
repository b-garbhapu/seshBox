using System.IO;
using System.Text.Json;

namespace SeshBox.Models;

public class AppSettings
{
    public List<ServiceEntry> Services { get; set; } = new();
}

public class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "seshBox", "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path));
                if (loaded != null) return loaded;
            }
        }
        catch
        {
            // Corrupt settings fall back to defaults.
        }

        var defaults = new AppSettings
        {
            Services = Catalog.All
                .Where(s => Catalog.DefaultIds.Contains(s.Id))
                .Select(s => s.Clone())
                .ToList()
        };
        Save(defaults);
        return defaults;
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
