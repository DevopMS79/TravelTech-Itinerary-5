using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;



namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeTicket
    {
        public string TicketNumber { get; set; }

        public int Coupon { get; set; }

        public int SegmentNumber { get; set; }

        public string PassengerName { get; set; }

        public string Airline { get; set; }

        public string Status { get; set; }

        public string OriginalIssue { get; set; } = "";

        public string ExchangedFor { get; set; } = "";

        public string RecordLocator { get; set; } = "";

        public string SeatNumber { get; set; } = "";

        // SDK Enrichment
        public BridgeTicketDetails TicketDetails { get; set; }

        public BridgeTicketSegment Segment { get; set; }

        public List<BridgeExchangeTicket> ExchangeTickets { get; set; } =
            new List<BridgeExchangeTicket>();
    }
}