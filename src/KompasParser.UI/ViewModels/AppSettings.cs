using System.IO;
using System.Text.Json;

namespace KompasParser.UI.ViewModels;

/// <summary>
/// Простые настройки приложения, сохраняющиеся в %AppData%/KompasParser/settings.json.
/// </summary>
public sealed class AppSettings
{
    public string DefaultJsonPath { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "KompasParser", "result.json");

    public string DefaultExcelPath { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "KompasParser", "operations.xlsx");

    public string KompasExePath { get; set; } = string.Empty;

    public bool AutoStartKompas { get; set; } = true;
    public bool AutoRefreshOnDocumentChange { get; set; } = true;
    public bool MakeKompasVisible { get; set; } = true;

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KompasParser", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var text = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(text) ?? new AppSettings();
            }
        }
        catch { /* ignored — вернём дефолт */ }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsPath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* ignored */ }
    }
}
