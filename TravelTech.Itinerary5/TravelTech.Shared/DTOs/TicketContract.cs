namespace TravelTech.Shared.DTOs;

public class TicketContract
{
    public string TicketNumber { get; set; } = "";

    public string SeatNumber { get; set; } = "";

    public int Coupon { get; set; }

    public string PassengerName { get; set; } = "";

    public string Airline { get; set; } = "";

    public string Status { get; set; } = "";

    // Which flight this coupon actually covers - previously unavailable
    // per-ticket-row, now populated from the SDK-enriched segment data.
    public string CarrierCode { get; set; } = "";

    public int FlightNumber { get; set; }

    public string OriginAirport { get; set; } = "";

    public string DestinationAirport { get; set; } = "";

    // True when this ticket document is part of a conjunction set (the
    // itinerary required more than one physical ticket document).
    public bool HasConjuctionTicket { get; set; }

    public string LastTicketNumber { get; set; } = "";

    public int BaggageAllowance { get; set; }

    public string BaggageAllowanceCode { get; set; } = "";

    public int BaggageWeightValue { get; set; }

    public string BaggageWeightUnit { get; set; } = "";
}