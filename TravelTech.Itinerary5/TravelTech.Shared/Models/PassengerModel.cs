using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class PassengerModel
{
    // Identity
    public string PassengerId { get; set; } = "";
    public string Title { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string MiddleName { get; set; } = "";
    public string LastName { get; set; } = "";

    // Travel
    public string PassengerType { get; set; } = "";   // ADT / CHD / INF
    public string TicketNumber { get; set; } = "";
    public string SeatNumber { get; set; } = "";
    public string MealCode { get; set; } = "";

    // Contact
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";

    // Documents
    public string PassportNumber { get; set; } = "";
    public string Nationality { get; set; } = "";

    // Loyalty
    public string FrequentFlyerNumber { get; set; } = "";

    // Convenience
    public string FullName =>
        $"{Title} {FirstName} {LastName}".Trim();
}