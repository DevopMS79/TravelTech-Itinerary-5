using TravelTech.Shared.DTOs;

namespace TravelTech.Connector.SampleData;

public static class SampleBookingContractFactory
{
    public static BookingContract Create()
    {
        return new BookingContract
        {
            PNR = "ABC123",

            Passengers =
            {
                new PassengerContract
                {
                    Title = "MR",
                    FirstName = "Mustafa",
                    LastName = "Fakhruddin",
                    Email = "mustafa@test.com",
                    TicketNumber = "1761234567890"
                }
            },

            Segments =
            {
                new SegmentContract
                {
                    MarketingAirline = "KU",
                    OperatingAirline = "KU",
                    FlightNumber = "858",
                    FromAirport = "KWI",
                    ToAirport = "DXB",
                    DepartureTime = DateTime.Now.AddHours(2),
                    ArrivalTime = DateTime.Now.AddHours(4)
                }
            },

            Tickets =
            {
                new TicketContract
                {
                    TicketNumber = "1761234567890",
                    PassengerName = "Mustafa Fakhruddin",
                    Status = "Issued"
                }
            },

            BaseFare = 100,
            Taxes = 20,
            ServiceCharge = 5
        };
    }
}