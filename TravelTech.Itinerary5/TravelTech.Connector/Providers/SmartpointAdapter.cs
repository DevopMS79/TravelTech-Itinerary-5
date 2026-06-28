using Travelport.TravelData;
using Travelport.TravelData.Helpers;
using TravelTech.Shared.DTOs;

namespace TravelTech.Connector.Providers;

public class SmartpointAdapter : ISmartpointAdapter
{
    public BookingContract Convert(BookingFile bookingFile)
    {
        ArgumentNullException.ThrowIfNull(bookingFile);

        var contract = new BookingContract();

        // ============================================================
        // Booking Information
        // ============================================================

        contract.PNR = bookingFile.RecordLocator;

        contract.CreatedDate = bookingFile.CreationDate;

        // ============================================================
        // Passenger Mapping
        // ============================================================

        foreach (var person in bookingFile.Passengers)
        {
            contract.Passengers.Add(
                new PassengerContract
                {
                    FirstName = person.FirstName,
                    MiddleName = person.MiddleName ?? "",
                    LastName = person.LastName,
                    PassengerType = person.PassengerType.ToString()
                });
        }

        // ============================================================
        // Segment Mapping
        // ============================================================

        // TODO

        // ============================================================
        // Ticket Mapping
        // ============================================================

        // TODO

        // ============================================================
        // Fare Mapping
        // ============================================================

        // TODO

        // ============================================================
        // Remarks Mapping
        // ============================================================

        // TODO

        foreach (var person in bookingFile.Passengers)
        {
            var middle = person.MiddleName;
        }

        return contract;
    }
}