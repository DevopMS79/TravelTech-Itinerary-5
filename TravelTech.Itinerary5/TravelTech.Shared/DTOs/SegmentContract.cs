namespace TravelTech.Shared.DTOs;

public class SegmentContract
{
    public string Airline { get; set; } = "";

    public string FlightNumber { get; set; } = "";

    public string FromAirport { get; set; } = "";

    public string ToAirport { get; set; } = "";

    public DateTime DepartureTime { get; set; }

    public DateTime ArrivalTime { get; set; }
}