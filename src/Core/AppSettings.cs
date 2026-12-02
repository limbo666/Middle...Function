using System.Text.Json;

namespace MiddleClickBlocker.Core;

/// <summary>
/// Persists user preferences and per-app middle-click rules in %AppData%\MiddleClickBlocker\settings.json.
/// </summary>
public sealed class AppSettings
{
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MiddleClickBlocker");

    private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public bool BlockMiddleClick { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
    public List<AppRule> Rules { get; set; } = new();

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.Rules ??= new List<AppRule>();
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults if the file is corrupted or unreadable.
        }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Non-fatal: ignore persistence errors so tray operation is never interrupted.
        }
    }
}
