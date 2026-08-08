namespace TravelTech.Shared.DTOs;

public class PassengerContract
{
    // Identity
    public string Title { get; set; } = "";

    public string FirstName { get; set; } = "";

    public string MiddleName { get; set; } = "";

    public string LastName { get; set; } = "";

    // Travel
    public string PassengerType { get; set; } = "";

    public string TicketNumber { get; set; } = "";

    // Contact
    public string Email { get; set; } = "";

    public string FrequentFlyerNumber { get; set; } = "";
}