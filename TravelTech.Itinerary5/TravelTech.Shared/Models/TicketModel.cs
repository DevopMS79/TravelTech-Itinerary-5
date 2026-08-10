using System;

namespace TravelTech.Shared.Models;

public class TicketModel
{
    // ============================================================
    // Identity
    // ============================================================

    public string TicketReference { get; set; } = "";

    public string TicketNumber { get; set; } = "";

    public string SeatNumber { get; set; } = "";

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
    // Flight / Conjunction (which coupon this row actually covers)
    // ============================================================

    public string CarrierCode { get; set; } = "";

    public int FlightNumber { get; set; }

    public string OriginAirport { get; set; } = "";

    public string DestinationAirport { get; set; } = "";

    public bool HasConjuctionTicket { get; set; }

    public string LastTicketNumber { get; set; } = "";

    public int BaggageAllowance { get; set; }

    public string BaggageAllowanceCode { get; set; } = "";

    public int BaggageWeightValue { get; set; }

    public string BaggageWeightUnit { get; set; } = "";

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

    public string DisplayBaggage =>
    BaggageAllowance <= 0
        ? ""
        : BaggageWeightValue > 0
            ? $"{BaggageAllowance}{BaggageAllowanceCode} ({BaggageWeightValue}{BaggageWeightUnit})"
            : $"{BaggageAllowance}{BaggageAllowanceCode}";

    public string DisplayFlight =>
        string.IsNullOrWhiteSpace(CarrierCode)
            ? ""
            : $"{CarrierCode}{FlightNumber} {OriginAirport}-{DestinationAirport}";

    public string ConjunctionLabel =>
        HasConjuctionTicket ? "Conjunction" : "";
}