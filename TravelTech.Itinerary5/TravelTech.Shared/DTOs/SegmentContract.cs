namespace TravelTech.Shared.DTOs;

public class SegmentContract
{
    // Airline
    public string MarketingAirline { get; set; } = "";

    public string MarketingAirlineName { get; set; } = "";

    public string OperatingAirline { get; set; } = "";

    public string FlightNumber { get; set; } = "";

    public string BookingClass { get; set; } = "";

    public string CabinClassName { get; set; } = "";

    public string Aircraft { get; set; } = "";

    public string Status { get; set; } = "";

    // Airports
    public string FromAirport { get; set; } = "";

    public string FromAirportName { get; set; } = "";

    public string FromCity { get; set; } = "";

    public string FromCountry { get; set; } = "";

    public string ToAirport { get; set; } = "";

    public string ToAirportName { get; set; } = "";

    public string ToCity { get; set; } = "";

    public string ToCountry { get; set; } = "";

    public string DepartureTerminal { get; set; } = "";

    public string ArrivalTerminal { get; set; } = "";

    // Schedule
    public DateTime DepartureTime { get; set; }

    public DateTime ArrivalTime { get; set; }

    public int SegmentNumber { get; set; }

    public bool IsFirstReturnSegment { get; set; }
}