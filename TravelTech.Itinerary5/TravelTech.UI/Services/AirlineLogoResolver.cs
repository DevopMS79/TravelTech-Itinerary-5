using System;
using System.Windows.Media.Imaging;

namespace TravelTech.UI.Services;

public static class AirlineLogoResolver
{
    private static readonly AirlineLogoService _logoService = new();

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
}