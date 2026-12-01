using System;
using System.IO;

namespace TravelTech.Core.Services;

public static class ApplicationFolderService
{
    public static readonly string BasePath =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData),
            "TravelTech");

    public static void Initialize()
    {
        Directory.CreateDirectory(BasePath);

        Directory.CreateDirectory(Path.Combine(BasePath, "Settings"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Templates"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Logs"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Branding"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Exports"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Inbox"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Outbox"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Temp"));
        Directory.CreateDirectory(Path.Combine(BasePath, "Data"));
        Directory.CreateDirectory(Path.Combine(BasePath, "AirlineLogos"));
    }
}