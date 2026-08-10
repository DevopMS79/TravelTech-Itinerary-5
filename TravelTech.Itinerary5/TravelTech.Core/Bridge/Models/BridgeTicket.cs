using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Core.Bridge.Models
{
    public class BridgeTicket
    {
        public string TicketNumber { get; set; }

        public string SeatNumber { get; set; }

        public int Coupon { get; set; }

        public string PassengerName { get; set; }

        public string Airline { get; set; }

        public string Status { get; set; }

        // SDK Enrichment - mirrors the Smartpoint plugin's BridgeTicket
        // shape so this data survives the JSON round-trip instead of being
        // silently dropped during deserialization.
        public BridgeTicketDetails TicketDetails { get; set; }

        public BridgeTicketSegment Segment { get; set; }
    }
}