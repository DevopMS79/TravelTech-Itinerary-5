namespace TravelTech.Shared.DTOs;

public class TaxContract
{
    public string Code { get; set; } = "";
    public decimal Amount { get; set; }
}

public class BookingContract
{
    public string PNR { get; set; } = "";

    public List<PassengerContract> Passengers { get; set; } = new();

    public DateTime CreatedDate { get; set; }

    public bool TicketHasBeenIssued { get; set; }

    public bool ETicketExists { get; set; }

    public string TicketIssuanceType { get; set; } = "";

    public DateTime? TicketActionDate { get; set; }

    public List<SegmentContract> Segments { get; set; } = new();

    public List<RemarkContract> Remarks { get; set; } = new();

    public List<TicketContract> Tickets { get; set; } = new();

    public decimal BaseFare { get; set; }

    public decimal Taxes { get; set; }

    public decimal ServiceCharge { get; set; }

    public string Currency { get; set; } = "";

    // Individual tax codes/amounts.
    public List<TaxContract> TaxBreakdown { get; set; } = new();

    public List<ContactContract> Contacts { get; set; } = new();

    public List<ServiceContract> Services { get; set; } = new();

    public List<EmdContract> Emds { get; set; } = new();
}