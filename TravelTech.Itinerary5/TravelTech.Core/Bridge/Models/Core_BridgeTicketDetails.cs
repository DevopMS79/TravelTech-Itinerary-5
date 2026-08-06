using System;

namespace TravelTech.Core.Bridge.Models
{
    // Mirrors TravelTech.Smartpoint.Bridge.Models.BridgeTicketDetails so the
    // JSON exported by the Smartpoint plugin deserializes into matching
    // property names here. Keep field names in sync with that class.
    public class BridgeTicketDetails
    {
        public string TicketNumber { get; set; }

        public string FullTicketNumber { get; set; }

        public string FullName { get; set; }

        public string AirlineCode { get; set; }

        public string LastTicketNumber { get; set; }

        public bool HasConjuctionTicket { get; set; }

        public string ItineraryInvoiceNumber { get; set; }

        public string Currency { get; set; }

        public string Fare { get; set; }

        public string TicketType { get; set; }

        public DateTime VendorIssueDate { get; set; }
    }
}