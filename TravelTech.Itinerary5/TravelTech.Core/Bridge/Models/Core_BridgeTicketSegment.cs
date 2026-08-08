using System;

namespace TravelTech.Core.Bridge.Models
{
    // Mirrors TravelTech.Smartpoint.Bridge.Models.BridgeTicketSegment so the
    // JSON exported by the Smartpoint plugin deserializes into matching
    // property names here. Keep field names in sync with that class.
    public class BridgeTicketSegment
    {
        public string TicketNumber { get; set; }

        public int ConjuctionTicketSequenceNumber { get; set; }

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

        public int BaggageWeightValue { get; set; }

        public string BaggageWeightUnit { get; set; }

        public string Currency { get; set; }

        public string CouponFare { get; set; }

        public string Route { get; set; }

        public bool IsOpenSegment { get; set; }
    }
}