using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class SegmentModel
{
    public string Airline { get; set; } = "";

    public string FlightNumber { get; set; } = "";

    public string FromAirport { get; set; } = "";

    public string ToAirport { get; set; } = "";

    public DateTime DepartureTime { get; set; }

    public DateTime ArrivalTime { get; set; }

    public string Cabin { get; set; } = "";

    public string Status { get; set; } = "";
}