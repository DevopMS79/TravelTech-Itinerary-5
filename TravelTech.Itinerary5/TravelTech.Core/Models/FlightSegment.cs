using System;

namespace TravelTech.Core.Models
{
    public class FlightSegment
    {
        public string Airline { get; set; }

        public string FlightNumber { get; set; }

        public string From { get; set; }

        public string To { get; set; }

        public DateTime Departure { get; set; }

        public DateTime Arrival { get; set; }
    }
}