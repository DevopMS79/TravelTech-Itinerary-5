using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Travelport.TravelData.Cache;

namespace TravelTech.Smartpoint.Diagnostics
{
    internal static class SdkExplorer
    {
        private static readonly string LogFile =
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TravelTech",
                "Logs",
                "SdkExplorer.log");

        public static void Run()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogFile));

                if (!File.Exists(LogFile))
                {
                    File.WriteAllText(LogFile, "");
                }

                Log("");
                Log("========================================");
                Log($"SDK Explorer started: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

                Log("========== SDK Explorer ==========");

                var provider = new TravelTech.Smartpoint.Services.ReferenceProvider();

                provider.GetAircraft("320");

                Log("");
                Log("========== END ==========");
            }
            catch (Exception ex)
            {
                try
                {
                    Log(ex.ToString());
                }
                catch
                {
                    // Diagnostic logging must not crash the application.
                }
            }
        }

        private static void Log(string text)
        {
            File.AppendAllText(
                LogFile,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}{Environment.NewLine}");
        }
    }
}