using TravelTech.Shared.DTOs;
using Travelport.TravelData;

namespace TravelTech.Connector.Providers;

public interface ISmartpointAdapter
{
    BookingContract Convert(BookingFile bookingFile);
}