using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;
using Xceed.Document.NET;
using Xceed.Words.NET;
using Color = System.Drawing.Color;

namespace TravelTech.PDF;

// Compact/Minimal Word layout matching ItineraryPdfGeneratorTest1.
public static class ItineraryWordGeneratorTest1
{
    public static void Generate(
        string outputPath,
        BookingModel booking,
        AgencySettingsModel agency,
        ItineraryPdfOptions options,
        Dictionary<string, string>? airlineLogoPaths = null)
    {
        new JourneyEngine().BuildJourneys(booking);

        using var document = DocX.Create(outputPath);

        var headerLine = document.InsertParagraph();
        if (!string.IsNullOrWhiteSpace(agency.AgencyName))
            headerLine.Append(agency.AgencyName).FontSize(13).Bold();
        headerLine.Append("   ").Append($"PNR: {booking.PNR}").FontSize(12).Bold();
        headerLine.Append("   ").Append($"[{BookingStatusHelper.GetStatus(booking)}]")
            .FontSize(9).Color(Color.RoyalBlue);

        document.InsertParagraph().InsertHorizontalLine(
            HorizontalBorderPosition.bottom, BorderStyle.Tcbs_single, 6, 1, Color.LightGray);

        document.InsertParagraph("PASSENGERS").FontSize(8).Bold().Color(Color.Gray).SpacingBefore(8);
        foreach (var p in booking.Passengers)
        {
            document.InsertParagraph($"{p.FullName}  •  {p.PassengerType}  •  Ticket {p.TicketNumber}")
                .FontSize(9);
        }

        document.InsertParagraph("FLIGHTS").FontSize(8).Bold().Color(Color.Gray).SpacingBefore(10);
        bool shownReturn = false;
        foreach (var segment in booking.Segments)
        {
            if (segment.IsReturnSegment && !shownReturn)
            {
                document.InsertParagraph("Return").FontSize(8).Bold().Color(Color.DarkBlue).SpacingBefore(4);
                shownReturn = true;
            }

            var flightLine = document.InsertParagraph();
            flightLine.Append($"{segment.MarketingAirline} {segment.FlightNumber}  ").Bold();
            flightLine.Append($"{segment.FromAirport} -> {segment.ToAirport}  ");
            flightLine.Append($"{segment.DepartureTime:ddd dd MMM HH:mm} - {segment.ArrivalTime:HH:mm}")
                .Color(Color.Gray);

            if (segment.IsConnection)
            {
                document.InsertParagraph(
                    $"  Layover: {segment.LayoverDuration.Hours}h {segment.LayoverDuration.Minutes}m")
                    .FontSize(8).Color(Color.DarkOrange);
            }
        }

        document.InsertParagraph("E-TICKET").FontSize(8).Bold().Color(Color.Gray).SpacingBefore(10);
        foreach (var g in booking.Tickets.GroupBy(t => t.TicketNumber))
        {
            var seats = string.Join(", ", g.Select(t => t.SeatNumber).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            var baggage = string.Join(", ", g.Select(t => t.DisplayBaggage).Where(b => !string.IsNullOrWhiteSpace(b)).Distinct());

            document.InsertParagraph($"{g.Key}  •  Seat: {(string.IsNullOrEmpty(seats) ? "-" : seats)}  •  Baggage: {baggage}")
                .FontSize(9);
        }

        if (options.ShowFare)
        {
            var markup = options.CalculateMarkupAmount(booking.Fare.TotalFare);
            var total = booking.Fare.TotalFare + markup;
            var label = options.AllowFareEditing ? "Selling Fare" : "Total Fare";

            document.InsertParagraph("FARE").FontSize(8).Bold().Color(Color.Gray).SpacingBefore(10);
            document.InsertParagraph(
                $"Base: {booking.Fare.Currency} {booking.Fare.BaseFare:N2}  •  Taxes: {booking.Fare.Currency} {booking.Fare.Taxes:N2}")
                .FontSize(9);
            document.InsertParagraph($"{label}: {booking.Fare.Currency} {total:N2}").Bold().FontSize(10);
        }

        document.InsertParagraph()
            .Append("This itinerary is not a boarding pass. Generated via TravelTech Itinerary 5.")
            .FontSize(7).Color(Color.Gray).Alignment = Alignment.center;

        document.Save();
    }
}