using System;

namespace TravelTech.Shared.Models;

public class SegmentModel
{
    // ============================================================
    // Identity
    // ============================================================

    public string SegmentReference { get; set; } = "";

    public int SegmentNumber { get; set; }

    // ============================================================
    // Airline
    // ============================================================

    public string MarketingAirline { get; set; } = "";

    public string MarketingAirlineName { get; set; } = "";

    public string OperatingAirline { get; set; } = "";

    public string FlightNumber { get; set; } = "";

    public string BookingClass { get; set; } = "";

    public string CabinClassName { get; set; } = "";

    public string DisplayBookingClass =>
        string.IsNullOrWhiteSpace(CabinClassName)
            ? BookingClass
            : $"{CabinClassName} ({BookingClass})";

    public string Cabin { get; set; } = "";

    public string Aircraft { get; set; } = "";

    public string Status { get; set; } = "";

    // ============================================================
    // Airports
    // ============================================================

    public string FromAirport { get; set; } = "";

    public string FromAirportName { get; set; }

    public string ToAirport { get; set; } = "";

    public string ToAirportName { get; set; }

    public string FromCity { get; set; }

    public string FromCountry { get; set; }

    public string ToCity { get; set; }

    public string ToCountry { get; set; }

    public string DepartureTerminal { get; set; } = "";

    public string ArrivalTerminal { get; set; } = "";

    // ============================================================
    // Schedule
    // ============================================================

    public DateTime DepartureTime { get; set; }

    public DateTime ArrivalTime { get; set; }

    // ============================================================
    // Passenger Services
    // ============================================================

    public string SeatNumber { get; set; } = "";

    public string MealCode { get; set; } = "";

    public string BaggageAllowance { get; set; } = "";

    // ============================================================
    // Journey Analysis
    // ============================================================

    public int JourneyNumber { get; set; }

    public bool IsConnection { get; set; }

    public bool IsStopover { get; set; }

    public bool IsReturnSegment { get; set; }

    public bool IsFirstReturnSegment { get; set; }

    public TimeSpan LayoverDuration { get; set; }

    // ============================================================
    // Computed
    // ============================================================

    public TimeSpan Duration => ArrivalTime - DepartureTime;

    public string DisplayDuration =>
        $"{(int)Duration.TotalHours}h {Duration.Minutes}m";

    public string DisplayFlight =>
        $"{MarketingAirline} {FlightNumber}";

    public string DisplayFromAirport =>
    string.IsNullOrWhiteSpace(FromCity)
        ? FromAirport
        : $"{FromAirport} - {FromCity} ({FromCountry})";
        
    public string DisplayFromAirportName =>
        string.IsNullOrWhiteSpace(FromAirportName)
            ? ""
            : $"{FromAirportName} -";

    public string DisplayToAirportName =>
        string.IsNullOrWhiteSpace(ToAirportName)
            ? ""
            : $"{ToAirportName} -";

    public string DisplayToAirport =>
        string.IsNullOrWhiteSpace(ToCity)
            ? ToAirport
            : $"{ToAirport} - {ToCity} ({ToCountry})";
}