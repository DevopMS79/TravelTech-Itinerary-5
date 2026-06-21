using System.IO;
using System.Text.Json;
using TravelTech.Shared.Models;

namespace TravelTech.Core.Services;

public static class SettingsFileService
{
    private static readonly string SettingsFile =
        Path.Combine(
            ApplicationFolderService.BasePath,
            "Settings",
            "settings.json");

    public static void Save(ApplicationSettingsModel settings)
    {
        var json = JsonSerializer.Serialize(
            settings,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        File.WriteAllText(SettingsFile, json);
    }

    public static ApplicationSettingsModel Load()
    {
        if (!File.Exists(SettingsFile))
            return new ApplicationSettingsModel();

        string json = File.ReadAllText(SettingsFile);

        return JsonSerializer.Deserialize<ApplicationSettingsModel>(json)
               ?? new ApplicationSettingsModel();
    }
}