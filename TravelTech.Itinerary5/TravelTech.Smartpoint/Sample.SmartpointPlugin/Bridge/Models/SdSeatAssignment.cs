namespace TravelTech.Smartpoint.Bridge.Models
{
    internal sealed class SdSeatAssignment
    {
        // Matches BridgeTicket.Coupon - *SD's segment numbering lines up
        // directly with the PNR's coupon numbering.
        public int SegmentNumber { get; set; }

        public int PassengerNumber { get; set; }

        public string PassengerName { get; set; }

        public string SeatNumber { get; set; }

        public string Status { get; set; }
    }
}