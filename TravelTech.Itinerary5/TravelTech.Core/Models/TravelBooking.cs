using System.Collections.Generic;

namespace TravelTech.Core.Models
{
    public class TravelBooking
    {
        public string RecordLocator { get; set; }

        public List<Passenger> Passengers { get; set; } = new();

        public List<FlightSegment> Flights { get; set; } = new();

        public List<TicketInfo> Tickets { get; set; } = new();

        public List<string> Remarks { get; set; } = new();
    }
}