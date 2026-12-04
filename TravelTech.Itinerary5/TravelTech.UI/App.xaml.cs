using System;
using System.IO;
using System.Windows;
using TravelTech.Core.Services.Reference.Repositories;
using TravelTech.Core.Services;

namespace TravelTech.UI;

public partial class App : Application
{
    // Kept alive for the app's whole lifetime (not tied to any one
    // window/view) so TT5 clicks are picked up regardless of which
    // screen is currently showing.
    private BridgeFileWatcherService? _bridgeWatcher;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplicationFolderService.Initialize();

        ApplicationLogger.Initialize(
            enableDiagnosticLogging: SettingsFileService.Load().EnableDiagnosticLogging);

        // Register global exception handlers
        this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

        string databasePath =
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Data",
                "Reference.db");

        ApplicationLogger.Information(
            "Reference database initialization started.");

        var repository =
            new AirlineRepository(databasePath);

        repository.Initialize();

        ApplicationLogger.Information(
            "Reference database initialized successfully.");

        StartBridgeWatcher();
    }

    private void StartBridgeWatcher()
    {
        var bridgeFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TravelTech", "Bridge");

        // FileSystemWatcher throws if the folder doesn't exist yet - on a
        // genuinely fresh install, TT5 may not have been clicked even
        // once, so CurrentBooking.json (and this folder) might not exist
        // when the app first launches.
        Directory.CreateDirectory(bridgeFolder);

        _bridgeWatcher = new BridgeFileWatcherService(bridgeFolder);
        _bridgeWatcher.BookingChanged += OnBookingChanged;
    }

    private void OnBookingChanged(object? sender, EventArgs e)
    {
        // FileSystemWatcher events fire on a background thread - all UI
        // work (window activation, reloading the booking view) has to be
        // marshalled back onto the UI thread.
        Dispatcher.Invoke(() =>
        {
            if (MainWindow == null)
                return;

            if (MainWindow.WindowState == WindowState.Minimized)
                MainWindow.WindowState = WindowState.Normal;

            MainWindow.Activate();

            if (MainWindow is MainWindow mainWindow)
            {
                mainWindow.ReloadCurrentBooking();
            }
        });
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ApplicationLogger.Information(
            "TT5 application shutting down.");

        _bridgeWatcher?.Dispose();

        ApplicationLogger.Close();

        base.OnExit(e);
    }

    private void App_DispatcherUnhandledException(
    object sender,
    System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        ApplicationLogger.Error(
            "Unhandled WPF UI exception.",
            e.Exception);
    }

    private void CurrentDomain_UnhandledException(
        object sender,
        UnhandledExceptionEventArgs e)
    {
        ApplicationLogger.Error(
            "Unhandled application exception.",
            e.ExceptionObject as Exception);
    }

    private void TaskScheduler_UnobservedTaskException(
        object? sender,
        UnobservedTaskExceptionEventArgs e)
    {
        ApplicationLogger.Error(
            "Unobserved background task exception.",
            e.Exception);
    }
}