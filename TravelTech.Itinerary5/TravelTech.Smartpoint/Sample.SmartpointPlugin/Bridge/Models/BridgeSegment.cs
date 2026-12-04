using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeSegment
    {
        public string MarketingAirline { get; set; }

        public string MarketingAirlineName { get; set; }

        public string OperatingAirline { get; set; }

        public string FlightNumber { get; set; }

        public string BookingClass { get; set; }

        public string CabinClassName { get; set; }

        public string Status { get; set; }

        public string Aircraft { get; set; }

        public string FromAirport { get; set; }

        public string FromAirportName { get; set; }

        public string ToAirport { get; set; }

        public string ToAirportName { get; set; }

        public string FromCity { get; set; }

        public string FromCountry { get; set; }        

        public string ToCity { get; set; }

        public string ToCountry { get; set; }

        public string DepartureTerminal { get; set; }

        public string ArrivalTerminal { get; set; }

        public string DepartureTime { get; set; }

        public string ArrivalTime { get; set; }

        public int SegmentNumber { get; set; }

        public bool IsFirstReturnSegment { get; set; }

    }
}