using TravelTech.Shared.DTOs;
using TravelTech.Shared.Models;
using System.Linq;

namespace TravelTech.Core.Mappers;

public static class BookingMapper
{
    public static BookingModel Map(
        BookingContract contract)
    {
        var booking = new BookingModel();

        booking.PNR = contract.PNR;
        booking.CreatedDate = contract.CreatedDate;

        booking.TicketHasBeenIssued = contract.TicketHasBeenIssued;

        booking.ETicketExists = contract.ETicketExists;

        booking.TicketIssuanceType = contract.TicketIssuanceType;

        booking.TicketActionDate = contract.TicketActionDate;

        foreach (var passenger in contract.Passengers)
        {
            booking.Passengers.Add(
                new PassengerModel
                {
                    Title = passenger.Title,
                    FirstName = passenger.FirstName,
                    MiddleName = passenger.MiddleName,
                    LastName = passenger.LastName,

                    PassengerType = passenger.PassengerType,

                    Email = passenger.Email,

                    FrequentFlyerNumber = passenger.FrequentFlyerNumber,

                    TicketNumber = passenger.TicketNumber
                });
        }

        foreach (var segment in contract.Segments)
        {
            booking.Segments.Add(
                new SegmentModel
                {
                    MarketingAirline = segment.MarketingAirline,

                    MarketingAirlineName = segment.MarketingAirlineName,

                    OperatingAirline = segment.OperatingAirline,

                    FlightNumber = segment.FlightNumber,

                    SegmentNumber = segment.SegmentNumber,

                    BookingClass = segment.BookingClass,

                    CabinClassName = segment.CabinClassName,
                                        
                    Aircraft = segment.Aircraft,

                    Status = segment.Status,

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

                    DepartureTime = segment.DepartureTime,

                    ArrivalTime = segment.ArrivalTime,

                    IsFirstReturnSegment = segment.IsFirstReturnSegment,
                });
        }

        foreach (var ticket in contract.Tickets)
        {
            booking.Tickets.Add(
                new TicketModel
                {
                    TicketNumber = ticket.TicketNumber,

                    SeatNumber = ticket.SeatNumber,

                    Coupon = ticket.Coupon,

                    PassengerName = ticket.PassengerName,

                    Airline = ticket.Airline,

                    Status = ticket.Status,

                    CarrierCode = ticket.CarrierCode,

                    FlightNumber = ticket.FlightNumber,

                    OriginAirport = ticket.OriginAirport,

                    DestinationAirport = ticket.DestinationAirport,

                    HasConjuctionTicket = ticket.HasConjuctionTicket,

                    LastTicketNumber = ticket.LastTicketNumber,

                    BaggageAllowance = ticket.BaggageAllowance,

                    BaggageAllowanceCode = ticket.BaggageAllowanceCode,

                    BaggageWeightValue = ticket.BaggageWeightValue,

                    BaggageWeightUnit = ticket.BaggageWeightUnit
                });
        }

        booking.Fare = new FareModel
        {
            Currency = contract.Currency,

            BaseFare = contract.BaseFare,

            Taxes = contract.Taxes,

            ServiceCharge = contract.ServiceCharge,

            TotalFare =
                contract.BaseFare +
                contract.Taxes +
                contract.ServiceCharge,

            TaxBreakdown = contract.TaxBreakdown
                .Select(t => new TaxLineItem { Code = t.Code, Amount = t.Amount })
                .ToList()
        };

        foreach (var remark in contract.Remarks)
        {
            booking.Remarks.Add(
                new RemarkModel
                {
                    Category = remark.Category,

                    VendorCode = remark.VendorCode,

                    Text = remark.Text,

                    CreatedDate = remark.CreatedDate
                });
        }


        foreach (var contact in contract.Contacts)
        {
            booking.Contacts.Add(
                new ContactModel
                {
                    Type = contact.Type,
                    Value = contact.Value
                });
        }


        foreach (var service in contract.Services)
        {
            booking.Services.Add(
                new ServiceModel
                {
                    Code = service.Code,

                    Description = service.Description,

                    PassengerName = service.PassengerName,

                    Status = service.Status,

                    VendorCode = service.VendorCode,

                    RawText = service.RawText,

                    PassportNumber = service.PassportNumber,

                    Nationality = service.Nationality,

                    PassportExpiry = service.PassportExpiry,

                    Email = service.Email,

                    Mobile = service.Mobile
                });
        }

        foreach (var emd in contract.Emds)
        {
            booking.Emds.Add(
                new EmdModel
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


        return booking;
    }
}