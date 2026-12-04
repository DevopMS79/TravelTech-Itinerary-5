using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using TravelTech.Core.Services;

namespace TravelTech.UI.Services;

public static class AirlineLogoResolver
{
    private static readonly AirlineLogoService _logoService = new();

    // Temp files for logos pulled out of WPF's embedded resources, so
    // TravelTech.PDF (a plain library with no WPF dependency) can read
    // them as ordinary file paths - same pattern as the agency logo.
    private static readonly string TempLogoFolder =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData),
            "TravelTech",
            "AirlineLogos");

    public static string? GetAirlineCode(string airline)
    {
        if (string.IsNullOrWhiteSpace(airline))
            return null;

        string code = airline
            .Split('-', 2)[0]
            .Trim()
            .ToUpperInvariant();

        return string.IsNullOrWhiteSpace(code)
            ? null
            : code;
    }

    public static BitmapImage? GetLogo(string airline)
    {
        string? code = GetAirlineCode(airline);

        if (string.IsNullOrWhiteSpace(code))
            return null;

        // 1. Runtime cache
        var cachedLogo =
            _logoService.GetLocalLogo(code);

        if (cachedLogo != null)
            return cachedLogo;

        // 2. Bundled installation logo
        try
        {
            var uri = new Uri(
                $"pack://application:,,,/Assets/Airlines/{code}.png",
                UriKind.Absolute);

            return new BitmapImage(uri);
        }
        catch
        {
            return null;
        }
    }

    // Same resolution chain as GetLogo, but returns a real file path on
    // disk instead of a WPF BitmapImage - for handing to TravelTech.PDF's
    // generators, which take plain file paths (same as agency.LogoFilePath)
    // and have no WPF dependency of their own. Async because the
    // network-download tier (AirlineLogoService.DownloadAndCacheLogoAsync)
    // already is.
    public static async Task<string?> GetLogoFilePathAsync(string airline)
    {
        ApplicationLogger.Debug(
            "Airline logo file resolution started.");

        string? code = GetAirlineCode(airline);

        if (string.IsNullOrWhiteSpace(code))
            return null;

        // 1. Runtime cache - AirlineLogoService already stores these as
        // loose PNG files, so the path is already exactly what we need.
        var cachedPath = _logoService.GetLocalLogoPath(code);

        if (cachedPath != null)
        {
            ApplicationLogger.Debug(
                "Airline logo resolved from runtime cache.");

            return cachedPath;
        }

        // 2. Bundled installation logo - embedded WPF resource, not a
        // loose file. Extract it to a temp file so it has a real path.
        var extractedPath = TryExtractBundledLogoToTemp(code);

        if (extractedPath != null)
        {
            ApplicationLogger.Debug(
                "Airline logo resolved from bundled resource.");

            return extractedPath;
        }

        // 3. Online download - AirlineLogoService already writes this to
        // its own cache folder as a loose file; re-check that cache path
        // after downloading rather than duplicating the write logic here.
        
        ApplicationLogger.Debug(
            "Airline logo online download started.");

        var downloaded = await _logoService.DownloadAndCacheLogoAsync(code);

        if (downloaded != null)
        {
            ApplicationLogger.Information(
                "Airline logo downloaded and cached successfully.");

            return _logoService.GetLocalLogoPath(code);
        }

        ApplicationLogger.Warning(
            "Airline logo could not be resolved.");

        return null;        
    }

    private static string? TryExtractBundledLogoToTemp(string code)
    {
        try
        {
            var uri = new Uri(
                $"pack://application:,,,/Assets/Airlines/{code}.png",
                UriKind.Absolute);

            var resourceInfo = Application.GetResourceStream(uri);

            if (resourceInfo == null)
                return null;

            Directory.CreateDirectory(TempLogoFolder);

            var tempFilePath = Path.Combine(TempLogoFolder, $"{code}.png");

            using (var fileStream = File.Create(tempFilePath))
            {
                resourceInfo.Stream.CopyTo(fileStream);
            }

            return tempFilePath;
        }
        catch
        {
            // Not bundled for this carrier - normal, not an error.
            return null;
        }
    }
}