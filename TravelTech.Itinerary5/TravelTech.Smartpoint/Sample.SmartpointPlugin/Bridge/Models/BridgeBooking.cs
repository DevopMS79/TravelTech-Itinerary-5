using System;
using System.Collections.Generic;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeTaxLineItem
    {
        public string Code { get; set; } = "";
        public decimal Amount { get; set; }
    }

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

        // Individual tax codes/amounts (e.g. YQ 6.800, YR 8.800), parsed
        // from the raw FARE line's TAX entries. Taxes (above) remains the
        // summed total for backward compatibility with anything that
        // already reads it; this is the new per-code breakdown.
        public List<BridgeTaxLineItem> TaxBreakdown { get; set; } = new List<BridgeTaxLineItem>();
    }
}