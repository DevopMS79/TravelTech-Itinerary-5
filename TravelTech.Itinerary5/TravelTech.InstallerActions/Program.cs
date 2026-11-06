using System;

namespace TravelTech.InstallerActions
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            LogDiagnostic("Main called. Args: [" + string.Join(" ", args ?? new string[0]) + "]");

            try
            {
                ParseArgs(args);
                LogDiagnostic("ParseArgs completed without throwing.");
            }
            catch (Exception ex)
            {
                LogDiagnostic("ParseArgs THREW: " + ex);
            }
        }

        // TEMP DIAGNOSTIC - writes to a fixed, always-writable location so we
        // can see exactly what happened during a silent install-time Custom
        // Action run, which has no visible console output.
        private static void LogDiagnostic(string message)
        {
            try
            {
                string logPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "TT5InstallerActions.log");

                System.IO.File.AppendAllText(
                    logPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " - " + message + Environment.NewLine);
            }
            catch
            {
                // If even logging fails, there's nothing more we can do here.
            }
        }

        private static void ParseArgs(string[] args)
        {
            if (args == null || args.Length == 0)
                return;

            switch (args[0].ToLower())
            {
                case "/action=config":
                    ExecuteConfig(args);
                    break;

                case "/action=sp":
                    ExecuteSmartPoint(args);
                    break;

                case "/action=cache":
                    ExecuteCache(args);
                    break;
            }
        }

        private static void ExecuteCache(string[] args)
        {
            SmartpointHelper helper = new SmartpointHelper();
            helper.DeletePluginCache();
        }

        private static void ExecuteConfig(string[] args)
        {
            ConfigHelper helper = new ConfigHelper();

            if (args.Length < 2)
                return;

            if (args[1].ToLower() == "/mode=create")
            {
                string folderName = GetValue("folder", args);
                string fileName = GetValue("file", args);

                helper.CreateConfigFile(
                    folderName,
                    fileName);
            }
            else if (args[1].ToLower() == "/mode=delete")
            {
                string fileName = GetValue("file", args);

                helper.DeleteConfigFile(fileName);
            }
        }

        private static string GetValue(
            string key,
            string[] args)
        {
            string prefix = "/" + key + "=";

            foreach (string argument in args)
            {
                if (argument.StartsWith(
                    prefix,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return argument
                        .Substring(prefix.Length)
                        .Trim('"');
                }
            }

            return string.Empty;
        }

        private static void ExecuteSmartPoint(string[] args)
        {
            SmartpointHelper helper =
                new SmartpointHelper();

            if (helper.IsSmartPointInstalled())
            {
                Console.WriteLine(
                    "Smartpoint is installed.");
            }
        }
    }
}