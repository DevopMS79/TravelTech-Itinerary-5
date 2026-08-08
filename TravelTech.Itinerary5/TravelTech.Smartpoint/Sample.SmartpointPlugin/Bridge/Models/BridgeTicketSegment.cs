using System;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeTicketSegment
    {
        // The actual physical ticket document this coupon is printed on.
        // In a conjunction ticket, different coupons can live on different
        // document numbers even though they belong to the same itinerary.
        public string TicketNumber { get; set; }

        // Which document in the conjunction set this coupon belongs to
        // (1, 2, 3...). 0/1 generally means "not part of a conjunction set"
        // or "first/only document" depending on how the host reports it.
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