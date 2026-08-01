using System;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeTicketDetails
    {
        public string TicketNumber { get; set; }

        public string FullName { get; set; }

        public string AirlineCode { get; set; }

        public string LastTicketNumber { get; set; }

        public string ItineraryInvoiceNumber { get; set; }

        public string Currency { get; set; }

        public string Fare { get; set; }

        public string TicketType { get; set; }

        public DateTime VendorIssueDate { get; set; }
    }
}