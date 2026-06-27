using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TravelTech.Shared.Models;

namespace TravelTech.Core.SampleData;

public static class SampleBookingFactory
{
    public static BookingModel Create()
    {
        return new BookingModel
        {
            PNR = "ABC123",

            CreatedDate = DateTime.Now,

            Passengers =
            {
                new PassengerModel
                {
                    Title = "MR",
                    FirstName = "Mustafa",
                    LastName = "Fakhruddin",
                    TicketNumber = "1761234567890",
                    Email = "mustafa@test.com"
                }
            },

            Segments =
            {
                new SegmentModel
                {
                    MarketingAirline = "EK",
                    FlightNumber = "858",
                    FromAirport = "KWI",
                    ToAirport = "DXB",
                    DepartureTime = DateTime.Today.AddHours(10),
                    ArrivalTime = DateTime.Today.AddHours(12),
                    Cabin = "Economy",
                    Status = "Confirmed"
                }
            },

            Tickets =
            {
                new TicketModel
                {
                    TicketNumber = "1761234567890",
                    PassengerName = "Mustafa Fakhruddin",
                    Status = "Issued"
                }
            },

            Fare = new FareModel
            {
                BaseFare = 100,
                Taxes = 20,
                ServiceCharge = 5,
                TotalFare = 125
            }
        };
    }
}