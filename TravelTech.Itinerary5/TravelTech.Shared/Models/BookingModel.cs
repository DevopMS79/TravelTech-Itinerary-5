namespace TravelTech.Shared.Models;

public class BookingModel
{
    // ============================================================
    // Booking Information
    // ============================================================

    public string BookingReference { get; set; } = "";

    public string PNR { get; set; } = "";

    public string BookingStatus { get; set; } = "";

    public DateTime CreatedDate { get; set; }

    public bool TicketHasBeenIssued { get; set; }

    public bool ETicketExists { get; set; }

    public string TicketIssuanceType { get; set; } = "";

    public DateTime? TicketActionDate { get; set; }

    public DateTime? LastModifiedDate { get; set; }

    public string AgencyName { get; set; } = "";

    // ============================================================
    // Travellers
    // ============================================================

    public List<PassengerModel> Passengers { get; set; } = new();

    // ============================================================
    // Journey
    // ============================================================

    public List<SegmentModel> Segments { get; set; } = new();

    // ============================================================
    // Ticketing
    // ============================================================

    public List<TicketModel> Tickets { get; set; } = new();

    // ============================================================
    // Pricing
    // ============================================================

    public FareModel Fare { get; set; } = new();

    // ============================================================
    // Additional Information
    // ============================================================

    public List<RemarkModel> Remarks { get; set; } = new();

    public List<ContactModel> Contacts { get; set; } = new();

    public List<ServiceModel> Services { get; set; } = new();

    public List<EmdModel> Emds { get; set; } = new();

    // ============================================================
    // Computed
    // ============================================================

    public int PassengerCount => Passengers.Count;

    public int SegmentCount => Segments.Count;

    public int TicketCount => Tickets.Count;

    public bool HasFlights => Segments.Any();

    public bool HasTickets => Tickets.Any();

}