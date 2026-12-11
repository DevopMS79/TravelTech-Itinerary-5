using System;
using System.IO;
using System.Text;

namespace TravelTech.InstallerActions
{
    public class ConfigHelper
    {
        private const string TT5PluginFolder =
            @"C:\Program Files\TravelTechnology\TravelTechnology Itinerary";

        public void CreateConfigFile(string folderName, string fileName)
        {
            // Always use the actual machine-wide TT5 plugin folder. This
            // avoids command-line quoting problems caused by spaces in
            // "Program Files".
            string xml = ConstructXML(TT5PluginFolder);

            // Machine-wide Smartpoint location.
            WriteFile(
                @"C:\Program Files (x86)\Travelport\Smartpoint\PluginLocations",
                fileName,
                xml);

            // Every existing user profile.
            foreach (string userFolder in Directory.GetDirectories(@"C:\Users"))
            {
                string profileName = Path.GetFileName(userFolder);

                if (profileName.Equals("Public", StringComparison.OrdinalIgnoreCase) ||
                    profileName.Equals("Default", StringComparison.OrdinalIgnoreCase) ||
                    profileName.Equals("Default User", StringComparison.OrdinalIgnoreCase) ||
                    profileName.Equals("All Users", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                WritePluginLocationForProfile(userFolder, fileName, xml);
            }

            // Default profile: used as the template for future Windows users.
            WritePluginLocationForProfile(
                @"C:\Users\Default",
                fileName,
                xml);
        }

        public void DeleteConfigFile(string fileName)
        {
            DeleteFile(
                @"C:\Program Files (x86)\Travelport\Smartpoint\PluginLocations",
                fileName);

            foreach (string userFolder in Directory.GetDirectories(@"C:\Users"))
            {
                DeletePluginLocationForProfile(userFolder, fileName);
            }

            DeletePluginLocationForProfile(@"C:\Users\Default", fileName);
        }

        private void WritePluginLocationForProfile(
            string userFolder,
            string fileName,
            string xml)
        {
            string roaming = Path.Combine(userFolder, "AppData", "Roaming");

            WriteFile(
                Path.Combine(roaming, "Travelport", "Smartpoint", "PluginLocations"),
                fileName,
                xml);

            WriteFile(
                Path.Combine(roaming, "Travelport", "Smartpoint", "Core", "PluginLocations"),
                fileName,
                xml);
        }

        private void DeletePluginLocationForProfile(
            string userFolder,
            string fileName)
        {
            string roaming = Path.Combine(userFolder, "AppData", "Roaming");

            DeleteFile(
                Path.Combine(roaming, "Travelport", "Smartpoint", "PluginLocations"),
                fileName);

            DeleteFile(
                Path.Combine(roaming, "Travelport", "Smartpoint", "Core", "PluginLocations"),
                fileName);
        }

        private void WriteFile(string folderPath, string fileName, string content)
        {
            try
            {
                Directory.CreateDirectory(folderPath);

                File.WriteAllText(
                    Path.Combine(folderPath, fileName),
                    content,
                    Encoding.UTF8);
            }
            catch
            {
                // A profile may be inaccessible, or Smartpoint may not be
                // installed. This must not fail the entire installation.
            }
        }

        private void DeleteFile(string folderPath, string fileName)
        {
            try
            {
                string path = Path.Combine(folderPath, fileName);

                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private string ConstructXML(string folderName)
        {
            StringBuilder xml = new StringBuilder();

            xml.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\" ?>");
            xml.AppendLine("<root>");
            xml.AppendLine("<folder relative=\"false\">" + folderName + "</folder>");
            xml.AppendLine("</root>");

            return xml.ToString();
        }
    }
}