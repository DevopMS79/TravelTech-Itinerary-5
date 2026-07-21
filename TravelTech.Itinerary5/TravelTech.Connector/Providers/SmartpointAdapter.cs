using Travelport.TravelData;
using Travelport.TravelData.Domain.Common;
using Travelport.TravelData.Helpers;
using Travelport.TravelData.UniversalApiAir;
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

        var firstReturnSegment = bookingFile.AirSegments
            .OrderBy(s => s.StartDateTime)
            .Skip(2)
            .FirstOrDefault();

        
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

                    ArrivalTime = segment.StartDateTime + segment.Duration,

                    IsFirstReturnSegment =
                        firstReturnSegment != null &&
                        segment.Origin.ToString() == firstReturnSegment.Origin.ToString() &&
                        segment.Destination.ToString() == firstReturnSegment.Destination.ToString() &&
                        segment.FlightNumber == firstReturnSegment.FlightNumber,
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
                
        // ============================================================
        // Contact Mapping
        // ============================================================

        // Phone Numbers
        foreach (var phone in bookingFile.PhoneNumbers)
        {
            contract.Contacts.Add(
                new ContactContract
                {
                    Type = "Phone",
                    Value = phone.PhoneNumber
                });
        }

        // Email Addresses
        foreach (var email in bookingFile.EmailAddresses)
        {
            contract.Contacts.Add(
                new ContactContract
                {
                    Type = "Email",
                    Value = email.Address ?? ""
                });
        }


        // TODO TEST

        

        return contract;
    }
}