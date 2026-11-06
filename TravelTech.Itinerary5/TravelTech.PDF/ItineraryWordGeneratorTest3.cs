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

// Table-heavy/Dense Word layout matching ItineraryPdfGeneratorTest3.
public static class ItineraryWordGeneratorTest3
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

        var headerTable = document.AddTable(1, 3);
        headerTable.Design = TableDesign.None;
        headerTable.Rows[0].Cells[0].Paragraphs[0].Append(agency.AgencyName ?? "").FontSize(12).Bold();
        headerTable.Rows[0].Cells[1].Paragraphs[0].Append($"PNR: {booking.PNR}").FontSize(11).Bold().Alignment = Alignment.center;
        headerTable.Rows[0].Cells[2].Paragraphs[0].Append(BookingStatusHelper.GetStatus(booking))
            .FontSize(10).Bold().Color(Color.RoyalBlue).Alignment = Alignment.right;
        document.InsertTable(headerTable);
        document.InsertParagraph().SpacingAfter(6);

        // Passengers
        var paxTable = document.AddTable(booking.Passengers.Count + 1, 3);
        paxTable.Design = TableDesign.TableGrid;
        paxTable.Rows[0].Cells[0].FillColor = Color.DimGray;
        paxTable.Rows[0].Cells[1].FillColor = Color.DimGray;
        paxTable.Rows[0].Cells[2].FillColor = Color.DimGray;
        paxTable.Rows[0].Cells[0].Paragraphs[0].Append("PASSENGER").FontSize(7).Bold().Color(Color.White);
        paxTable.Rows[0].Cells[1].Paragraphs[0].Append("TYPE").FontSize(7).Bold().Color(Color.White);
        paxTable.Rows[0].Cells[2].Paragraphs[0].Append("TICKET NUMBER").FontSize(7).Bold().Color(Color.White);
        for (int i = 0; i < booking.Passengers.Count; i++)
        {
            var p = booking.Passengers[i];
            paxTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(p.FullName).FontSize(8);
            paxTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(p.PassengerType).FontSize(8);
            paxTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(p.TicketNumber).FontSize(8);
        }
        document.InsertTable(paxTable);
        document.InsertParagraph().SpacingAfter(6);

        // Flights
        var flightTable = document.AddTable(booking.Segments.Count + 1, 6);
        flightTable.Design = TableDesign.TableGrid;
        string[] flightHeaders = { "FLIGHT", "FROM", "TO", "DEPART", "ARRIVE", "CLASS" };
        for (int c = 0; c < flightHeaders.Length; c++)
        {
            flightTable.Rows[0].Cells[c].FillColor = Color.DimGray;
            flightTable.Rows[0].Cells[c].Paragraphs[0].Append(flightHeaders[c]).FontSize(7).Bold().Color(Color.White);
        }
        for (int i = 0; i < booking.Segments.Count; i++)
        {
            var segment = booking.Segments[i];
            flightTable.Rows[i + 1].Cells[0].Paragraphs[0].Append($"{segment.MarketingAirline} {segment.FlightNumber}").FontSize(8);
            flightTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(segment.FromAirport).FontSize(8);
            flightTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(segment.ToAirport).FontSize(8);
            flightTable.Rows[i + 1].Cells[3].Paragraphs[0].Append($"{segment.DepartureTime:ddd dd MMM HH:mm}").FontSize(8);
            flightTable.Rows[i + 1].Cells[4].Paragraphs[0].Append($"{segment.ArrivalTime:HH:mm}").FontSize(8);
            flightTable.Rows[i + 1].Cells[5].Paragraphs[0].Append(segment.DisplayBookingClass).FontSize(8);
        }
        document.InsertTable(flightTable);

        foreach (var segment in booking.Segments.Where(s => s.IsConnection))
        {
            document.InsertParagraph(
                $"Layover before {segment.FromAirport}: {segment.LayoverDuration.Hours}h {segment.LayoverDuration.Minutes}m")
                .FontSize(7).Color(Color.DarkOrange);
        }

        document.InsertParagraph().SpacingAfter(6);

        // E-Ticket
        var grouped = booking.Tickets.GroupBy(t => t.TicketNumber).ToList();
        var ticketTable = document.AddTable(grouped.Count + 1, 4);
        ticketTable.Design = TableDesign.TableGrid;
        string[] ticketHeaders = { "TICKET NUMBER", "PASSENGER", "SEAT", "BAGGAGE" };
        for (int c = 0; c < ticketHeaders.Length; c++)
        {
            ticketTable.Rows[0].Cells[c].FillColor = Color.DimGray;
            ticketTable.Rows[0].Cells[c].Paragraphs[0].Append(ticketHeaders[c]).FontSize(7).Bold().Color(Color.White);
        }
        for (int i = 0; i < grouped.Count; i++)
        {
            var g = grouped[i];
            var seats = string.Join(", ", g.Select(t => t.SeatNumber).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            var baggage = string.Join(", ", g.Select(t => t.DisplayBaggage).Where(b => !string.IsNullOrWhiteSpace(b)).Distinct());

            ticketTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(g.Key).FontSize(8);
            ticketTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(g.First().PassengerName).FontSize(8);
            ticketTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(seats).FontSize(8);
            ticketTable.Rows[i + 1].Cells[3].Paragraphs[0].Append(baggage).FontSize(8);
        }
        document.InsertTable(ticketTable);

        if (options.ShowFare)
        {
            var markup = options.CalculateMarkupAmount(booking.Fare.TotalFare);
            var total = booking.Fare.TotalFare + markup;
            var label = options.AllowFareEditing ? "SELLING FARE" : "TOTAL FARE";

            document.InsertParagraph().SpacingAfter(6);

            var fareTable = document.AddTable(2, 3);
            fareTable.Design = TableDesign.TableGrid;
            fareTable.Rows[0].Cells[0].FillColor = Color.DimGray;
            fareTable.Rows[0].Cells[1].FillColor = Color.DimGray;
            fareTable.Rows[0].Cells[2].FillColor = Color.DimGray;
            fareTable.Rows[0].Cells[0].Paragraphs[0].Append("BASE FARE").FontSize(7).Bold().Color(Color.White);
            fareTable.Rows[0].Cells[1].Paragraphs[0].Append("TAXES").FontSize(7).Bold().Color(Color.White);
            fareTable.Rows[0].Cells[2].Paragraphs[0].Append(label).FontSize(7).Bold().Color(Color.White);
            fareTable.Rows[1].Cells[0].Paragraphs[0].Append($"{booking.Fare.Currency} {booking.Fare.BaseFare:N2}").FontSize(8);
            fareTable.Rows[1].Cells[1].Paragraphs[0].Append($"{booking.Fare.Currency} {booking.Fare.Taxes:N2}").FontSize(8);
            fareTable.Rows[1].Cells[2].Paragraphs[0].Append($"{booking.Fare.Currency} {total:N2}").FontSize(8).Bold();

            document.InsertTable(fareTable);
        }

        document.InsertParagraph()
            .Append("This itinerary is not a boarding pass. Generated via TravelTech Itinerary 5.")
            .FontSize(7).Color(Color.Gray).Alignment = Alignment.center;

        document.Save();
    }
}