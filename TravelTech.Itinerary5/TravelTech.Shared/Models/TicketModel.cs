using System;

namespace TravelTech.Shared.Models;

public class TicketModel
{
    #region Identity

    public string TicketId { get; set; } = "";

    public string TicketNumber { get; set; } = "";

    #endregion

    #region Relationships

    public string PassengerId { get; set; } = "";

    public string PassengerName { get; set; } = "";

    #endregion

    #region Airline Information

    public string Airline { get; set; } = "";

    #endregion

    #region Ticket Information

    public DateTime? IssueDate { get; set; }

    public string Status { get; set; } = "";

    public string Currency { get; set; } = "";

    public decimal TotalFare { get; set; }

    #endregion

    #region Convenience Properties

    public bool IsIssued =>
        Status.Equals("Issued", StringComparison.OrdinalIgnoreCase);

    public string DisplayTicket =>
        $"{Airline} {TicketNumber}".Trim();

    #endregion
}