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

// Colorful/Branded Word layout matching ItineraryPdfGeneratorTest2.
public static class ItineraryWordGeneratorTest2
{
    private static readonly Color BrandColor = Color.FromArgb(21, 101, 192); // Blue.Darken2 equivalent

    public static void Generate(
        string outputPath,
        BookingModel booking,
        AgencySettingsModel agency,
        ItineraryPdfOptions options,
        Dictionary<string, string>? airlineLogoPaths = null)
    {
        new JourneyEngine().BuildJourneys(booking);

        using var document = DocX.Create(outputPath);

        // Header block - a full-width single-cell table with a colored
        // background, standing in for PDF's Background() color block.
        var headerTable = document.AddTable(1, 1);
        headerTable.Design = TableDesign.None;
        headerTable.Rows[0].Cells[0].FillColor = BrandColor;
        headerTable.Rows[0].Cells[0].MarginTop = 200;
        headerTable.Rows[0].Cells[0].MarginBottom = 200;
        headerTable.Rows[0].Cells[0].MarginLeft = 200;

        var headerCellP1 = headerTable.Rows[0].Cells[0].Paragraphs[0];
        if (!string.IsNullOrWhiteSpace(agency.AgencyName))
            headerCellP1.Append(agency.AgencyName).FontSize(20).Bold().Color(Color.White);

        var headerCellP2 = headerTable.Rows[0].Cells[0].InsertParagraph();
        headerCellP2.Append($"PNR: {booking.PNR}").FontSize(14).Bold().Color(Color.White);
        headerCellP2.Append("   ").Append(BookingStatusHelper.GetStatus(booking))
            .FontSize(9).Bold().Color(Color.LightBlue);

        document.InsertTable(headerTable);
        document.InsertParagraph().SpacingAfter(10);

        document.InsertParagraph("Passengers").FontSize(13).Bold().Color(BrandColor).SpacingBefore(6);

        var paxTable = document.AddTable(booking.Passengers.Count + 1, 3);
        paxTable.Design = TableDesign.LightGridAccent1;
        paxTable.Rows[0].Cells[0].Paragraphs[0].Append("Name").Bold();
        paxTable.Rows[0].Cells[1].Paragraphs[0].Append("Type").Bold();
        paxTable.Rows[0].Cells[2].Paragraphs[0].Append("Ticket").Bold();
        for (int i = 0; i < booking.Passengers.Count; i++)
        {
            var p = booking.Passengers[i];
            paxTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(p.FullName);
            paxTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(p.PassengerType);
            paxTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(p.TicketNumber);
        }
        document.InsertTable(paxTable);

        document.InsertParagraph("Flight Itinerary").FontSize(13).Bold().Color(BrandColor).SpacingBefore(14);

        bool shownReturn = false;
        foreach (var segment in booking.Segments)
        {
            if (segment.IsReturnSegment && !shownReturn)
            {
                document.InsertParagraph("RETURN").FontSize(10).Bold().Color(Color.DarkOrange).SpacingBefore(8);
                shownReturn = true;
            }

            document.InsertParagraph($"{segment.MarketingAirline} {segment.FlightNumber}")
                .FontSize(11).Bold().Color(BrandColor).SpacingBefore(8);

            var routeLine = document.InsertParagraph();
            routeLine.Append($"{segment.FromAirport} {segment.DepartureTime:HH:mm}").FontSize(13).Bold();
            routeLine.Append("   ->   ");
            routeLine.Append($"{segment.ArrivalTime:HH:mm} {segment.ToAirport}").FontSize(13).Bold();

            document.InsertParagraph(
                $"{segment.DepartureTime:ddd, dd MMM yyyy}  •  {segment.DisplayDuration}  •  {segment.DisplayBookingClass}")
                .FontSize(8).Color(Color.Gray);

            if (segment.IsConnection)
            {
                document.InsertParagraph(
                    $"Layover: {segment.LayoverDuration.Hours}h {segment.LayoverDuration.Minutes}m")
                    .FontSize(8).Color(Color.DarkOrange);
            }
        }

        document.InsertParagraph("E-Ticket Details").FontSize(13).Bold().Color(BrandColor).SpacingBefore(14);

        var grouped = booking.Tickets.GroupBy(t => t.TicketNumber).ToList();
        var ticketTable = document.AddTable(grouped.Count + 1, 3);
        ticketTable.Design = TableDesign.LightGridAccent1;
        ticketTable.Rows[0].Cells[0].Paragraphs[0].Append("Ticket").Bold();
        ticketTable.Rows[0].Cells[1].Paragraphs[0].Append("Seat").Bold();
        ticketTable.Rows[0].Cells[2].Paragraphs[0].Append("Baggage").Bold();
        for (int i = 0; i < grouped.Count; i++)
        {
            var g = grouped[i];
            var seats = string.Join(", ", g.Select(t => t.SeatNumber).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            var baggage = string.Join(", ", g.Select(t => t.DisplayBaggage).Where(b => !string.IsNullOrWhiteSpace(b)).Distinct());

            ticketTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(g.Key);
            ticketTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(seats);
            ticketTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(baggage);
        }
        document.InsertTable(ticketTable);

        if (options.ShowFare)
        {
            var markup = options.CalculateMarkupAmount(booking.Fare.TotalFare);
            var total = booking.Fare.TotalFare + markup;
            var label = options.AllowFareEditing ? "Selling Fare" : "Total Fare";

            document.InsertParagraph().SpacingAfter(10);

            var fareTable = document.AddTable(1, 3);
            fareTable.Design = TableDesign.None;
            fareTable.Rows[0].Cells[0].FillColor = BrandColor;
            fareTable.Rows[0].Cells[1].FillColor = BrandColor;
            fareTable.Rows[0].Cells[2].FillColor = BrandColor;

            var c0 = fareTable.Rows[0].Cells[0].Paragraphs[0];
            c0.Append("Base Fare").FontSize(8).Color(Color.LightBlue);
            fareTable.Rows[0].Cells[0].InsertParagraph($"{booking.Fare.Currency} {booking.Fare.BaseFare:N2}").Color(Color.White);

            var c1 = fareTable.Rows[0].Cells[1].Paragraphs[0];
            c1.Append("Taxes").FontSize(8).Color(Color.LightBlue);
            fareTable.Rows[0].Cells[1].InsertParagraph($"{booking.Fare.Currency} {booking.Fare.Taxes:N2}").Color(Color.White);

            var c2 = fareTable.Rows[0].Cells[2].Paragraphs[0];
            c2.Append(label).FontSize(8).Color(Color.LightBlue);
            fareTable.Rows[0].Cells[2].InsertParagraph($"{booking.Fare.Currency} {total:N2}").FontSize(13).Bold().Color(Color.White);

            document.InsertTable(fareTable);
        }

        document.InsertParagraph()
            .Append("This itinerary is not a boarding pass. Generated via TravelTech Itinerary 5.")
            .FontSize(8).Color(Color.Gray).Alignment = Alignment.center;

        document.Save();
    }
}