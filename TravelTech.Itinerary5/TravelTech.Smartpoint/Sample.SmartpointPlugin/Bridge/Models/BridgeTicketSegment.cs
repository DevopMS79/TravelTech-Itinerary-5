using System;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeTicketSegment
    {
        public string CarrierCode { get; set; }

        public string OriginAirport { get; set; }

        public string DestinationAirport { get; set; }

        public int FlightNumber { get; set; }

        public string ClassOfService { get; set; }

        public string FareBasisCode { get; set; }

        public string CouponStatus { get; set; }

        public DateTime DepartureDate { get; set; }

        public string BaggageAllowance { get; set; }

        public string BaggageAllowanceCode { get; set; }

        public string Currency { get; set; }

        public string CouponFare { get; set; }

        public string Route { get; set; }

        public bool IsOpenSegment { get; set; }
    }
}