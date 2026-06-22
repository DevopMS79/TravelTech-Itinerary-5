using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class BookingModel
{
    public string PNR { get; set; } = "";

    public DateTime CreatedDate { get; set; }

    public List<PassengerModel> Passengers { get; set; } = new();

    public List<SegmentModel> Segments { get; set; } = new();

    public List<TicketModel> Tickets { get; set; } = new();

    public FareModel Fare { get; set; } = new();
}
