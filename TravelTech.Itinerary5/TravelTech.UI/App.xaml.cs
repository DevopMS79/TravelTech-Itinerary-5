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
        EnsureSmartpointPluginLocation();

        string databasePath =
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Data",
                "Reference.db");

        var repository =
            new AirlineRepository(databasePath);

        repository.Initialize();

        StartBridgeWatcher();
    }

    private void EnsureSmartpointPluginLocation()
    {
        try
        {
            string pluginLocationsFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Travelport",
                "Smartpoint",
                "PluginLocations");

            Directory.CreateDirectory(pluginLocationsFolder);

            string pluginLocationFile = Path.Combine(
                pluginLocationsFolder,
                "TravelTechPlugins.xml");

            string expectedXml =
                "<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"yes\"?>" +
                "<root>" +
                "<folder relative=\"true\">C:\\Program Files (x86)\\TravelTechnology\\TravelTechnology Itinerary</folder>" +
                "</root>";

            if (!File.Exists(pluginLocationFile) ||
                !File.ReadAllText(pluginLocationFile).Contains(
                    "TravelTechnology Itinerary",
                    StringComparison.OrdinalIgnoreCase))
            {
                File.WriteAllText(pluginLocationFile, expectedXml);
            }
        }
        catch
        {
            // Smartpoint may not be installed on this PC. The application
            // must still start normally.
        }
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
        _bridgeWatcher?.Dispose();
        base.OnExit(e);
    }
}