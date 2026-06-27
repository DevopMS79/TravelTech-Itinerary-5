using TravelTech.Shared.DTOs;
using Travelport.TravelData;

namespace TravelTech.Connector.Providers;

public class SmartpointAdapter : ISmartpointAdapter
{
    public BookingContract Convert(BookingFile bookingFile)
    {
        if (bookingFile == null)
            throw new ArgumentNullException(nameof(bookingFile));

        var contract = new BookingContract();

        // Passenger Mapping
        // Segment Mapping
        // Ticket Mapping
        // Fare Mapping
        // Remarks Mapping
        // Services Mapping

        return contract;
    }
}