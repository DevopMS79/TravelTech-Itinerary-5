using TravelTech.Shared.Models;

namespace TravelTech.Core.Providers;

public interface IBookingProvider
{
    BookingModel? GetBooking(string pnr);
}