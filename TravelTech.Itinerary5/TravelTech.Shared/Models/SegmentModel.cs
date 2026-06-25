using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class SegmentModel
{
    public string SegmentId { get; set; } = "";

    public string Airline { get; set; } = "";

    public string OperatingAirline { get; set; } = "";

    public string FlightNumber { get; set; } = "";

    public string BookingClass { get; set; } = "";

    public string Cabin { get; set; } = "";

    public string FromAirport { get; set; } = "";

    public string ToAirport { get; set; } = "";

    public string DepartureTerminal { get; set; } = "";

    public string ArrivalTerminal { get; set; } = "";

    public DateTime DepartureTime { get; set; }

    public DateTime ArrivalTime { get; set; }

    public string Aircraft { get; set; } = "";

    public string Status { get; set; } = "";

    public TimeSpan Duration => ArrivalTime - DepartureTime;

    public string DisplayDuration =>$"{Duration.Hours}h {Duration.Minutes}m";

    public string DisplayFlight => $"{Airline} {FlightNumber}";

}