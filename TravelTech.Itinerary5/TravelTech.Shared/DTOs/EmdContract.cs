namespace TravelTech.Shared.DTOs
{
    public class EmdContract
    {
        public string EmdNumber { get; set; } = "";
        public string Type { get; set; } = "";
        public string PassengerName { get; set; } = "";
        public int Coupon { get; set; }
        public string Rfisc { get; set; } = "";
        public string Description { get; set; } = "";
        public string Value { get; set; } = "";
        public string IssueDate { get; set; } = "";
        public string Status { get; set; } = "";
        public string AssociatedTicketNumber { get; set; } = "";
        public string RawText { get; set; } = "";
    }
}