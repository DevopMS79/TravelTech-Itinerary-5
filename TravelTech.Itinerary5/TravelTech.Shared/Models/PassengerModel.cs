using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class PassengerModel
{
    // ============================================================
    // Identity
    // ============================================================

    public string PassengerReference { get; set; } = "";

    public string Title { get; set; } = "";

    public string FirstName { get; set; } = "";

    public string MiddleName { get; set; } = "";

    public string LastName { get; set; } = "";

    public DateTime? DateOfBirth { get; set; }


    // ============================================================
    // Travel
    // ============================================================

    // Original airline passenger type
    // Example: ADT / CHD / INF
    public string PassengerType { get; set; } = "";

    public string TicketNumber { get; set; } = "";

    public string SeatNumber { get; set; } = "";

    public string MealCode { get; set; } = "";


    // ============================================================
    // Contact
    // ============================================================

    public string Email { get; set; } = "";

    public string Phone { get; set; } = "";


    // ============================================================
    // Travel Documents
    // ============================================================

    public string PassportNumber { get; set; } = "";

    public string Nationality { get; set; } = "";


    // ============================================================
    // Loyalty
    // ============================================================

    public string FrequentFlyerNumber { get; set; } = "";


    // ============================================================
    // Computed Properties
    // ============================================================

    public string FullName =>
        string.Join(" ",
            new[]
            {
                Title,
                FirstName,
                MiddleName,
                LastName
            }
            .Where(x => !string.IsNullOrWhiteSpace(x)));
}