using System.Reflection;

namespace TravelTech.UI.Services;

public static class AppVersion
{
    public static Version Current { get; } =
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);

    public static string Display =>
        $"{Current.Major}.{Current.Minor}.{Math.Max(Current.Build, 0)}";
}