using System;

namespace TravelTech.Shared.Models;

public class TicketModel
{
    // ============================================================
    // Identity
    // ============================================================

    public string TicketReference { get; set; } = "";

    public string TicketNumber { get; set; } = "";

    // ============================================================
    // Relationships
    // ============================================================

    public string PassengerReference { get; set; } = "";

    public string PassengerName { get; set; } = "";

    // ============================================================
    // Ticket Information
    // ============================================================

    public int Coupon { get; set; }

    public string Airline { get; set; } = "";

    public string PlatingCarrier { get; set; } = "";

    public DateTime? IssueDate { get; set; }

    public string Status { get; set; } = "";

    // ============================================================
    // Financial
    // ============================================================

    public string Currency { get; set; } = "";

    public decimal BaseFare { get; set; }

    public decimal Taxes { get; set; }

    public decimal TotalFare { get; set; }

    // ============================================================
    // Computed
    // ============================================================

    public bool IsIssued =>
        Status.Equals("Issued", StringComparison.OrdinalIgnoreCase);

    public string DisplayTicket =>
        $"{PlatingCarrier} {TicketNumber}".Trim();
}