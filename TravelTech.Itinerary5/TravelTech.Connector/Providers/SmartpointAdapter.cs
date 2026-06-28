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

        foreach (var segment in bookingFile.AirSegments)
        {
            contract.Segments.Add(
                new SegmentContract
                {
                    MarketingAirline = segment.Carrier.ToString(),
                    OperatingAirline = segment.Carrier.ToString(),

                    FlightNumber = segment.FlightNumber.ToString(),

                    BookingClass = segment.ClassOfService?.ToString() ?? "",

                    Aircraft = segment.EquipmentType.ToString(),

                    Status = segment.FlightStatus.ToString(),

                    FromAirport = segment.Origin.ToString(),

                    ToAirport = segment.Destination.ToString(),

                    ArrivalTerminal = segment.DestinationTerminal,

                    DepartureTime = segment.StartDateTime,

                    ArrivalTime = segment.StartDateTime + segment.Duration
                });
        }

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

        foreach (var remark in bookingFile.Remarks)
        {
            contract.Remarks.Add(
                new RemarkContract
                {
                    Category = remark.Category.ToString(),
                    Text = remark.Text
                });
        }

        // TODO

        foreach (var segment in bookingFile.AirSegments)
        {
            var remark = bookingFile.Remarks.FirstOrDefault();

        }

        return contract;
    }
}