using System;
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

        ApplicationLogger.Debug("Application settings save started.");

        File.WriteAllText(SettingsFile, json);

        ApplicationLogger.Information(
            "Application settings saved successfully.");
    }

    public static ApplicationSettingsModel Load()
    {
        ApplicationLogger.Debug("Application settings load started.");

        try
        {
            if (!File.Exists(SettingsFile))
            {
                ApplicationLogger.Warning(
                    "Application settings file not found. Using default settings.");

                return new ApplicationSettingsModel();
            }

            string json = File.ReadAllText(SettingsFile);

            var settings =
                JsonSerializer.Deserialize<ApplicationSettingsModel>(json);

            if (settings == null)
            {
                ApplicationLogger.Warning(
                    "Application settings deserialization returned empty. Using default settings.");

                return new ApplicationSettingsModel();
            }

            ApplicationLogger.Information(
                "Application settings loaded successfully.");

            return settings;
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error(
                "Application settings load failed.",
                ex);

            throw;
        }
    }
}