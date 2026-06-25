using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace TravelTech.Shared.Models;

public class BookingModel
{
    // Booking Identity
    public string BookingId { get; set; } = "";

    public string PNR { get; set; } = "";

    public string BookingStatus { get; set; } = "";

    public DateTime CreatedDate { get; set; }

    // Traveller Information
    public List<PassengerModel> Passengers { get; set; } = new();

    // Journey
    public List<SegmentModel> Segments { get; set; } = new();

    // Ticketing
    public List<TicketModel> Tickets { get; set; } = new();

    // Pricing
    public FareModel Fare { get; set; } = new();

    // Additional Information
    //public List<RemarkModel> Remarks { get; set; } = new();
    //public List<ContactModel> Contacts { get; set; } = new();

    // Convenience Properties
    public int PassengerCount => Passengers.Count;

    public int SegmentCount => Segments.Count;

    public int TicketCount => Tickets.Count;
}