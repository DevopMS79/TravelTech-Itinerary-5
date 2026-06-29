namespace TravelTech.Shared.DTOs;

public class BookingContract
{
    public string PNR { get; set; } = "";

    public List<PassengerContract> Passengers { get; set; } = new();

    public DateTime CreatedDate { get; set; }

    public List<SegmentContract> Segments { get; set; } = new();

    public List<RemarkContract> Remarks { get; set; } = new();

    public List<TicketContract> Tickets { get; set; } = new();

    public decimal BaseFare { get; set; }

    public decimal Taxes { get; set; }

    public decimal ServiceCharge { get; set; }

    public List<ContactContract> Contacts { get; set; } = new();

    public List<ServiceContract> Services { get; set; } = new();
}