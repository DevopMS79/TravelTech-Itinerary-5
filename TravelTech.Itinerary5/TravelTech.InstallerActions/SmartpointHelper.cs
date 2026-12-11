using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace TravelTech.InstallerActions
{
    public class SmartpointHelper
    {
        public bool IsSmartPointInstalled()
        {
            bool installed = !string.IsNullOrEmpty(GetSmartpointPath());

            return installed;
        }

        public bool IsSmartpointRunning()
        {
            var processList = Process.GetProcessesByName("Travelport.Smartpoint.App");

            if (processList != null && processList.Any())
                return true;
            else
                return false;
        }

        public void StarSmartpoint()
        {
            string path = GetSmartpointPath();

            Process.Start(path);
        }

        public void KillSmartpoint()
        {
            var p = Process.GetProcessesByName("Travelport.Smartpoint.App");

            if (p.Any())
            {
                Process process = (Process)p.First();
                process.Kill();
            }
        }

        public bool DeletePluginCache()
        {
            bool deleted = false;

            string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string fullPath = string.Format("{0}\\Travelport\\Smartpoint\\CachedPlugins.xml", appDataFolder);

            try
            {
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                    deleted = true;
                }

            }
            catch (Exception e)
            {

            }

            return deleted;
        }
        private string GetSmartpointPath()
        {
            string path = "";

            try
            {
                RegistryKey key = Registry.LocalMachine.OpenSubKey("Software\\Wow6432Node\\Travelport\\Smartpoint", false);

                if (key != null)
                {
                    object rawValue = key.GetValue("SmartpointDir");

                    string installDir = rawValue?.ToString();

                    if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
                    {
                        string filePath = String.Format("{0}\\{1}", installDir, "Travelport.Smartpoint.App.exe");

                        if (File.Exists(filePath))
                        {
                            path = filePath;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Registry access can genuinely fail (permissions, missing
                // key/value, different Smartpoint version storing it
                // differently) - none of that should crash the whole
                // install. Caller treats an empty path as "not found".
            }

            return path;
        }

        public string GetSmartpointPathForInstaller()
        {
            return GetSmartpointPath();
        }
    }
}