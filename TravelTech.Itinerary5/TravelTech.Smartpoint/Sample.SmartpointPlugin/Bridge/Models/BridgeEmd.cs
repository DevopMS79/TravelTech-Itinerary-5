namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeEmd
    {
        public string EmdNumber { get; set; }
        public string Type { get; set; }              // Added
        public string PassengerName { get; set; }
        public int Coupon { get; set; }               // Added (as int)
        public string Rfisc { get; set; }             // Added
        public string Description { get; set; }       // Added
        public string Value { get; set; }             // Added
        public string IssueDate { get; set; }
        public string Status { get; set; }
        public string AssociatedTicketNumber { get; set; }
        public string RawText { get; set; }
    }
}