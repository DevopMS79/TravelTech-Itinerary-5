using TravelTech.Core.Bridge.Models;
using TravelTech.Shared.DTOs;
using System.Linq;


namespace TravelTech.Core.Mappers;

public static class BridgeContractMapper
{
    public static BookingContract Map(BridgeDocument document)
    {
        var contract = new BookingContract();

        if (document == null)
            return contract;

        contract.PNR = document.Booking?.PNR ?? "";

        contract.BaseFare =
            document.Booking?.BaseFare ?? 0m;

        contract.Taxes =
            document.Booking?.Taxes ?? 0m;

        contract.ServiceCharge =
            document.Booking?.ServiceCharge ?? 0m;

        contract.Currency =
            document.Booking?.Currency ?? "";

        contract.TaxBreakdown = document.Booking?.TaxBreakdown?
            .Select(t => new TaxContract { Code = t.Code, Amount = t.Amount })
            .ToList() ?? new List<TaxContract>();


        if (DateTime.TryParse(document.Booking?.CreatedDate, out var created))
            contract.CreatedDate = created;

        contract.TicketHasBeenIssued =
            document.Booking?.TicketHasBeenIssued ?? false;

        contract.ETicketExists =
            document.Booking?.ETicketExists ?? false;

        contract.TicketIssuanceType =
            document.Booking?.TicketIssuanceType ?? "";

        if (DateTime.TryParse(document.Booking?.TicketActionDate, out var ticketAction))
        {
            contract.TicketActionDate = ticketAction;
        }


        // ----------------------------------------------------
        // Passengers
        // ----------------------------------------------------

        foreach (var passenger in document.Passengers)
        {
            contract.Passengers.Add(
                new PassengerContract
                {
                    Title = passenger.Title,

                    FirstName = passenger.FirstName,

                    MiddleName = passenger.MiddleName,

                    LastName = passenger.LastName,

                    PassengerType = passenger.PassengerType,

                    TicketNumber = passenger.TicketNumber,

                    Email = passenger.Email,

                    FrequentFlyerNumber = passenger.FrequentFlyerNumber
                });
        }


        // ----------------------------------------------------
        // Segments
        // ----------------------------------------------------

        foreach (var segment in document.Segments)
        {
            contract.Segments.Add(
                new SegmentContract
                {
                    MarketingAirline = segment.MarketingAirline,

                    MarketingAirlineName = segment.MarketingAirlineName,

                    OperatingAirline = segment.OperatingAirline,

                    FlightNumber = segment.FlightNumber,

                    SegmentNumber = segment.SegmentNumber,

                    IsFirstReturnSegment = segment.IsFirstReturnSegment,

                    BookingClass = segment.BookingClass,

                    CabinClassName = segment.CabinClassName,

                    Status = segment.Status,

                    Aircraft = segment.Aircraft,

                    FromAirport = segment.FromAirport,                    

                    FromAirportName = segment.FromAirportName,
                    
                    FromCity = segment.FromCity,

                    FromCountry = segment.FromCountry,

                    ToAirport = segment.ToAirport,

                    ToAirportName = segment.ToAirportName,

                    ToCity = segment.ToCity,

                    ToCountry = segment.ToCountry,

                    DepartureTerminal = segment.DepartureTerminal,

                    ArrivalTerminal = segment.ArrivalTerminal,

                    DepartureTime =
                        DateTime.TryParse(segment.DepartureTime, out var departure)
                            ? departure
                            : DateTime.MinValue,

                    ArrivalTime =
                        DateTime.TryParse(segment.ArrivalTime, out var arrival)
                            ? arrival
                            : DateTime.MinValue
                });

        }



        // ----------------------------------------------------
        // Contacts
        // ----------------------------------------------------

        foreach (var contact in document.Contacts)
        {
            contract.Contacts.Add(
                new ContactContract
                {
                    Type = contact.Type,
                    Value = contact.Value
                });
        }

        // ----------------------------------------------------
        // Remarks
        // ----------------------------------------------------

        foreach (var remark in document.Remarks)
        {
            contract.Remarks.Add(
                new RemarkContract
                {
                    Category = remark.Category,

                    VendorCode = remark.VendorCode,

                    Text = remark.Text,

                    CreatedDate =
                        DateTime.TryParse(remark.CreatedDate, out var remarkCreated)
                            ? remarkCreated
                            : DateTime.MinValue
                });
        }

        // ----------------------------------------------------
        // Services
        // ----------------------------------------------------

        foreach (var service in document.Services)
        {
            contract.Services.Add(
                new ServiceContract
                {
                    Code = service.Code,

                    Status = service.Status,

                    VendorCode = service.VendorCode,

                    PassengerName = service.PassengerName,

                    RawText = service.RawText,

                    PassportNumber = service.PassportNumber,

                    Nationality = service.Nationality,

                    PassportExpiry = service.PassportExpiry,

                    Email = service.Email,

                    Mobile = service.Mobile
                });
        }

        // ----------------------------------------------------
        // EMDs (Ancillary)
        // ----------------------------------------------------

        foreach (var emd in document.Emds)
        {
            contract.Emds.Add(
                new EmdContract
                {
                    EmdNumber = emd.EmdNumber,
                    Type = emd.Type,
                    PassengerName = emd.PassengerName,
                    Coupon = emd.Coupon,
                    Rfisc = emd.Rfisc,
                    Description = emd.Description,
                    Value = emd.Value,
                    IssueDate = emd.IssueDate,
                    Status = emd.Status,
                    AssociatedTicketNumber = emd.AssociatedTicketNumber,
                    RawText = emd.RawText
                });
        }

        // ----------------------------------------------------
        // Tickets
        // ----------------------------------------------------

        foreach (var ticket in document.Tickets)
        {
            contract.Tickets.Add(
                new TicketContract
                {
                    TicketNumber = ticket.TicketNumber,

                    SeatNumber = ticket.SeatNumber,

                    Coupon = ticket.Coupon,

                    PassengerName = ticket.PassengerName,

                    Airline = ticket.Airline,

                    Status = ticket.Status,

                    CarrierCode = ticket.Segment?.CarrierCode ?? "",

                    FlightNumber = ticket.Segment?.FlightNumber ?? 0,

                    OriginAirport = ticket.Segment?.OriginAirport ?? "",

                    DestinationAirport = ticket.Segment?.DestinationAirport ?? "",

                    HasConjuctionTicket = ticket.TicketDetails?.HasConjuctionTicket ?? false,

                    LastTicketNumber = ticket.TicketDetails?.LastTicketNumber ?? "",

                    BaggageAllowance = int.TryParse(ticket.Segment?.BaggageAllowance, out var _baggageAllowance)
                        ? _baggageAllowance
                        : 0,

                    BaggageAllowanceCode = ticket.Segment?.BaggageAllowanceCode ?? "",
                    BaggageWeightValue = ticket.Segment?.BaggageWeightValue ?? 0,
                    BaggageWeightUnit = ticket.Segment?.BaggageWeightUnit ?? ""
                });
        }



        return contract;

    }
}