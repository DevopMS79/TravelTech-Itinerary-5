using System;
using System.IO;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace TravelTech.Core.Services;

public static class ApplicationLogger
{
    private static readonly LoggingLevelSwitch LevelSwitch =
        new(LogEventLevel.Error);

    private static readonly object SyncLock = new();

    private static bool _initialized;

    public static void Initialize(bool enableDiagnosticLogging)
    {
        lock (SyncLock)
        {
            if (_initialized)
            {
                SetDiagnosticLogging(enableDiagnosticLogging);
                return;
            }

            var logFolder = Path.Combine(
                ApplicationFolderService.BasePath,
                "Logs");

            Directory.CreateDirectory(logFolder);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.ControlledBy(LevelSwitch)
                .WriteTo.File(
                    path: Path.Combine(logFolder, "TT5-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    fileSizeLimitBytes: 10 * 1024 * 1024,
                    rollOnFileSizeLimit: true,
                    shared: true,
                    outputTemplate:
                        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            _initialized = true;

            SetDiagnosticLogging(enableDiagnosticLogging);

            Log.Information("TT5 application logger initialized.");
        }
    }

    public static void SetDiagnosticLogging(bool enabled)
    {
        LevelSwitch.MinimumLevel =
            enabled ? LogEventLevel.Debug : LogEventLevel.Error;

        if (enabled)
        {
            Log.Information("Diagnostic logging enabled.");
        }
    }

    public static void Information(string message)
    {
        Log.Information("{LogMessage}", message);
    }

    public static void Debug(string message)
    {
        Log.Debug("{LogMessage}", message);
    }

    public static void Warning(string message)
    {
        Log.Warning("{LogMessage}", message);
    }

    public static void Error(string message, Exception? exception = null)
    {
        Log.Error(exception, "{LogMessage}", message);
    }

    public static void Close()
    {
        Log.CloseAndFlush();
        _initialized = false;
    }
}
