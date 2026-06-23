using TravelTech.Core.Providers;

namespace TravelTech.Core.Services;

public static class ProviderFactory
{
    public static IBookingProvider Create()
    {
        return new SampleBookingProvider();
    }
}