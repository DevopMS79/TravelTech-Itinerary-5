namespace TravelTech.Shared.DTOs;

public class TicketContract
{
    public string TicketNumber { get; set; } = "";

    public int Coupon { get; set; }

    public string PassengerName { get; set; } = "";

    public string Airline { get; set; } = "";

    public string Status { get; set; } = "";
}