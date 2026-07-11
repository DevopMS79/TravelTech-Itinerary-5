using System;
using System.IO;
using System.Timers;

namespace TravelTech.Core.Services;

public class BridgeFileWatcherService : IDisposable
{
    private readonly FileSystemWatcher _watcher;

    private readonly System.Timers.Timer _timer;

    public event EventHandler? BookingChanged;

    public BridgeFileWatcherService(string bridgeFolder)
    {
        _timer = new System.Timers.Timer(300);
        _timer.AutoReset = false;
        _timer.Elapsed += (_, _) =>
        {
            BookingChanged?.Invoke(this, EventArgs.Empty);
        };

        _watcher = new FileSystemWatcher(bridgeFolder)
        {
            Filter = "CurrentBooking.json",
            NotifyFilter =
                NotifyFilters.LastWrite |
                NotifyFilters.FileName |
                NotifyFilters.Size
        };

        _watcher.Changed += OnFileChanged;
        _watcher.Created += OnFileChanged;
        _watcher.Renamed += OnFileChanged;

        _watcher.EnableRaisingEvents = true;
    }

    private void OnFileChanged(object? sender, FileSystemEventArgs e)
    {
        _timer.Stop();
        _timer.Start();
    }

    public void Dispose()
    {
        _watcher.Dispose();
        _timer.Dispose();
    }
}