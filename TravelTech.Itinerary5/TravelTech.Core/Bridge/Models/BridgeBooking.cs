using System;

namespace TravelTech.Core.Bridge.Models
{
    public class BridgeBooking
    {
        public string PNR { get; set; }

        public string CreatedDate { get; set; }

        public bool TicketHasBeenIssued { get; set; }

        public bool ETicketExists { get; set; }

        public string TicketIssuanceType { get; set; }

        public string TicketActionDate { get; set; }
    }
}