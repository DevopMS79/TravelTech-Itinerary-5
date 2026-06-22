using TravelTech.Shared.Models;
using TravelTech.Core.SampleData;

namespace TravelTech.Core.Providers;

public class SampleBookingProvider : IBookingProvider
{
    public BookingModel? GetBooking(string pnr)
    {
        var booking = SampleBookingFactory.Create();

        if (booking.PNR.Equals(
            pnr,
            StringComparison.OrdinalIgnoreCase))
        {
            return booking;
        }

        return null;
    }
}