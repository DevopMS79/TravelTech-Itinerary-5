using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace TravelTech.UI.Services;

public sealed class AirlineLogoService
{
    private static readonly HttpClient _httpClient = new();

    private readonly string _cacheFolder;

    public AirlineLogoService()
    {
        _cacheFolder = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "MSTech",
            "TT5",
            "AirlineLogos");

        Directory.CreateDirectory(_cacheFolder);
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

        try
        {
            string url =
                $"https://images.kiwi.com/airlines/64/{code}.png";

            byte[] data =
                await _httpClient.GetByteArrayAsync(url);

            if (data.Length == 0)
                return null;

            await File.WriteAllBytesAsync(
                filePath,
                data);

            return LoadBitmap(filePath);
        }
        catch
        {
            return null;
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