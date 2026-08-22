using System;

namespace TravelTech.Core.Bridge.Models
{
    public class BridgeTicketDetails
    {
        public string TicketNumber { get; set; }

        public string FullTicketNumber { get; set; }

        public string FullName { get; set; }

        public string AirlineCode { get; set; }

        public string LastTicketNumber { get; set; }

        // The Travelport SDK's per-ticket response (TicketInformation) doesn't
        // expose a conjunction flag directly - only TicketNumber and
        // LastTicketNumber. If they differ, this ticket is part of a
        // conjunction set. Set by SdkBridgeMapper.
        public bool HasConjuctionTicket { get; set; }

        public string ItineraryInvoiceNumber { get; set; }

        public string Currency { get; set; }

        public string Fare { get; set; }

        // --------------------------------------------------------
        // Fare Details
        // --------------------------------------------------------

        public string BaseFareCurrency { get; set; }

        public decimal BaseFare { get; set; }

        public string EquivalentCurrency { get; set; }

        public decimal EquivalentFare { get; set; }

        public string TotalCurrency { get; set; }

        public decimal TotalFare { get; set; }

        public decimal Taxes { get; set; }

        public string TicketType { get; set; }

        public DateTime VendorIssueDate { get; set; }
    }
}