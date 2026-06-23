using TravelTech.Shared.DTOs;

namespace TravelTech.Connector.Providers;

public interface ISmartpointAdapter
{
    BookingContract? GetBooking(string pnr);
}