using TravelTech.Shared.Models;

namespace TravelTech.UI.Services;

public class SettingsService
{
    public ApplicationSettingsModel Settings { get; } = new();
}