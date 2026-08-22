using System;

namespace TravelTech.Core.Bridge.Models
{
    public class BridgeBooking
    {
        public string PNR { get; set; } = "";

        public string CreatedDate { get; set; } = "";

        // --------------------------------------------------------
        // Ticketing
        // --------------------------------------------------------

        public bool TicketHasBeenIssued { get; set; }

        public bool ETicketExists { get; set; }

        public string TicketIssuanceType { get; set; } = "";

        public string TicketActionDate { get; set; } = "";

        // --------------------------------------------------------
        // Fare
        // --------------------------------------------------------

        public decimal BaseFare { get; set; }

        public decimal Taxes { get; set; }

        public decimal ServiceCharge { get; set; }

        public decimal TotalFare { get; set; }

        public string Currency { get; set; } = "";
    }
}