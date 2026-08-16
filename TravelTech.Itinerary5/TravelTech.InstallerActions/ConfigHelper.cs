using System;
using System.IO;
using System.Text;

namespace TravelTech.InstallerActions
{
    public class ConfigHelper
    {
        public void CreateConfigFile(
            string folderName,
            string fileName)
        {
            string appDataFolder =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData);

            // Which folder Smartpoint actually scans depends on version:
            //   - 7.1 and earlier, or 7.2 with Marketplace disabled:
            //       [ProgramFilesFolder]\Travelport\Smartpoint\PluginLocations
            //       (confirmed directly by extracting and inspecting
            //       Smartpoint's own real installer MSI - it creates this
            //       exact folder and ships a default.xml into it)
            //   - 7.2+ with Marketplace enabled:
            //       %AppData%\Travelport\Smartpoint\Core\PluginLocations
            // We can't reliably detect which applies from here, so write
            // to all three candidates - an extra file in a folder that
            // isn't scanned is harmless, but missing the one that IS
            // scanned means the plugin silently never registers.
            string[] folderPaths =
            {
                @"C:\Program Files (x86)\Travelport\Smartpoint\PluginLocations",

                string.Format(
                    "{0}\\Travelport\\Smartpoint\\PluginLocations",
                    appDataFolder),

                string.Format(
                    "{0}\\Travelport\\Smartpoint\\Core\\PluginLocations",
                    appDataFolder),
            };

            string content =
                string.Format(
                    ConstructXML(),
                    folderName);

            foreach (string folderPath in folderPaths)
            {
                try
                {
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }

                    using (StreamWriter sw =
                           new StreamWriter(
                               folderPath + "\\" + fileName))
                    {
                        sw.WriteLine(content);
                    }
                }
                catch (Exception)
                {
                    // One candidate folder failing (e.g. doesn't apply to
                    // this Smartpoint version, or this specific one needs
                    // elevation we don't have in some edge case) shouldn't
                    // block the others.
                }
            }
        }

        public void DeleteConfigFile(
            string fileName)
        {
            string appDataFolder =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData);

            string[] folderPaths =
            {
                @"C:\Program Files (x86)\Travelport\Smartpoint\PluginLocations\" + fileName,

                string.Format(
                    "{0}\\Travelport\\Smartpoint\\PluginLocations\\{1}",
                    appDataFolder,
                    fileName),

                string.Format(
                    "{0}\\Travelport\\Smartpoint\\Core\\PluginLocations\\{1}",
                    appDataFolder,
                    fileName),
            };

            foreach (string folderPath in folderPaths)
            {
                try
                {
                    if (File.Exists(folderPath))
                    {
                        File.Delete(folderPath);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        private string ConstructXML()
        {
            StringBuilder sbXML =
                new StringBuilder();

            sbXML.AppendLine(
                "<?xml version=\"1.0\" encoding=\"utf-8\" ?>");

            sbXML.AppendLine(
                "<root>");

            sbXML.AppendLine(
                "<folder relative=\"false\">{0}</folder>");

            sbXML.AppendLine(
                "</root>");

            return sbXML.ToString();
        }
    }
}