using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using TravelTech.Core.Services;
using System.Collections.Concurrent;
using System.Threading;

namespace TravelTech.UI.Services;

public sealed class AirlineLogoService
{
    private static readonly HttpClient _httpClient = new();

    private static readonly ConcurrentDictionary<string, SemaphoreSlim>
    _downloadLocks = new();

    private readonly string _cacheFolder;

    public AirlineLogoService()
    {
        _cacheFolder = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData),
            "TravelTech",
            "AirlineLogos");

        Directory.CreateDirectory(_cacheFolder);

        ApplicationLogger.Debug(
            "Airline logo cache folder initialized.");
    }

    public BitmapImage? GetLocalLogo(string airlineCode)
    {
        if (string.IsNullOrWhiteSpace(airlineCode))
            return null;

        string code = airlineCode.Trim().ToUpperInvariant();

        string filePath = Path.Combine(
            _cacheFolder,
            $"{code}.png");

        if (!File.Exists(filePath))
            return null;

        try
        {
            return LoadBitmap(filePath);
        }
        catch
        {
            return null;
        }
    }

    // Same lookup as GetLocalLogo, but returns the file path itself
    // rather than a loaded WPF BitmapImage - for callers (like
    // AirlineLogoResolver.GetLogoFilePathAsync) that need a plain path to
    // hand to a non-WPF library.
    public string? GetLocalLogoPath(string airlineCode)
    {
        if (string.IsNullOrWhiteSpace(airlineCode))
            return null;

        string code = airlineCode.Trim().ToUpperInvariant();

        string filePath = Path.Combine(
            _cacheFolder,
            $"{code}.png");

        return File.Exists(filePath) ? filePath : null;
    }

    public async Task<BitmapImage?> DownloadAndCacheLogoAsync(
        string airlineCode)
    {
        if (string.IsNullOrWhiteSpace(airlineCode))
            return null;

        string code = airlineCode.Trim().ToUpperInvariant();

        string filePath = Path.Combine(
            _cacheFolder,
            $"{code}.png");

        var downloadLock = _downloadLocks.GetOrAdd(
            code,
            _ => new SemaphoreSlim(1, 1));

        await downloadLock.WaitAsync();

        try
        {
            // Another request may have downloaded this logo already.
            if (File.Exists(filePath))
            {
                try
                {
                    ApplicationLogger.Debug(
                        "Airline logo found in cache after waiting for download lock.");

                    return LoadBitmap(filePath);
                }
                catch
                {
                    // Remove invalid cache file and download again.
                    File.Delete(filePath);
                }
            }

            ApplicationLogger.Debug(
                "Airline logo download requested.");

            try
            {
                string url =
                    $"https://images.kiwi.com/airlines/64/{code}.png";

                ApplicationLogger.Debug(
                    "Airline logo download started.");

                byte[] data =
                    await _httpClient.GetByteArrayAsync(url);

                ApplicationLogger.Debug(
                    $"Airline logo download response received. Data size: {data.Length} bytes.");

                if (data.Length == 0)
                    return null;

                await File.WriteAllBytesAsync(
                    filePath,
                    data);

                var bitmap = LoadBitmap(filePath);

                ApplicationLogger.Information(
                    "Airline logo downloaded and cached successfully.");

                return bitmap;
            }
            catch (Exception ex)
            {
                ApplicationLogger.Warning(
                    "Airline logo download or cache operation failed.");

                ApplicationLogger.Debug(
                    $"Airline logo failure details: {ex.GetType().Name}");

                return null;
            }
        }
        finally
        {
            downloadLock.Release();
        }
    }

    private static BitmapImage LoadBitmap(string filePath)
    {
        using var stream =
            new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

        var image = new BitmapImage();

        image.BeginInit();
        image.CacheOption =
            BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();

        return image;
    }
}