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

public static class ItineraryWordGenerator
{
    public static void Generate(
        string outputPath,
        BookingModel booking,
        AgencySettingsModel agency,
        ItineraryPdfOptions options,
        Dictionary<string, string>? airlineLogoPaths = null)
    {
        airlineLogoPaths ??= new Dictionary<string, string>();

        // Same fix as the PDF generator - IsConnection/LayoverDuration are
        // never set by the normal mapping chain, only by BuildJourneys.
        new JourneyEngine().BuildJourneys(booking);

        using var document = DocX.Create(outputPath);

        // ============================================================
        // 1. Top: Logo and Agency Details
        // ============================================================
        ComposeHeader(document, agency);

        document.InsertParagraph().SpacingAfter(10);

        // ============================================================
        // 2. Passenger details with PNR Details and Status
        // ============================================================
        ComposePassengers(document, booking);

        // ============================================================
        // 3. Flight details
        // ============================================================
        ComposeFlights(document, booking, airlineLogoPaths);

        // ============================================================
        // 4. E-ticket Details with Seat / Ancillary / Meal
        // ============================================================
        ComposeTickets(document, booking);

        // ============================================================
        // 5. Fare Details (if checked)
        // ============================================================
        if (options.ShowFare)
        {
            ComposeFare(document, booking);
        }

        document.InsertParagraph()
            .Append("This itinerary is not a boarding pass. Generated via TravelTech Itinerary 5.")
            .FontSize(8).Color(Color.Gray).Alignment = Alignment.center;

        document.Save();
    }

    private static void ComposeHeader(DocX document, AgencySettingsModel agency)
    {
        bool hasLogo =
            !string.IsNullOrWhiteSpace(agency.LogoFilePath) &&
            File.Exists(agency.LogoFilePath);

        if (hasLogo)
        {
            // A 2-column, borderless table gives genuine side-by-side
            // positioning - the previous version used two separate,
            // stacked top-level paragraphs (logo on its own line, text on
            // the line below), which is why the logo appeared above the
            // agency name instead of beside it regardless of the
            // alignment setting. Right alignment swaps which column the
            // logo sits in; Center currently matches PDF's own behavior
            // (PDF's ComposeHeader also treats Center the same as Left -
            // no distinct center layout exists there either).
            var headerTable = document.AddTable(1, 2);
            headerTable.Design = TableDesign.None;
            headerTable.AutoFit = AutoFit.ColumnWidth;

            int logoColumn = agency.LogoAlignment == LogoAlignment.Right ? 1 : 0;
            int textColumn = logoColumn == 0 ? 1 : 0;

            // Explicit per-cell widths, not AutoFit.Contents - the latter
            // doesn't reliably keep cells in their assigned left/right
            // position in this library (confirmed: the logo rendered on
            // the wrong side despite logoColumn being set correctly).
            headerTable.Rows[0].Cells[logoColumn].Width = 100;
            headerTable.Rows[0].Cells[textColumn].Width = 350;

            var logoCell = headerTable.Rows[0].Cells[logoColumn];
            var image = document.AddImage(agency.LogoFilePath);
            var picture = image.CreatePicture(50, 100);
            logoCell.Paragraphs[0].AppendPicture(picture);

            ComposeAgencyTextInCell(headerTable.Rows[0].Cells[textColumn], agency);

            document.InsertTable(headerTable);
            document.InsertParagraph().SpacingAfter(4);
        }
        else
        {
            ComposeAgencyTextTopLevel(document, agency);
        }

        document.InsertParagraph().InsertHorizontalLine(HorizontalBorderPosition.bottom, BorderStyle.Tcbs_single, 6, 1, Color.LightGray);
    }

    // With-logo case: agency text lines go into the table cell alongside
    // the logo. A cell can hold multiple paragraphs - InsertParagraph on
    // the cell stacks each new line vertically within that cell, while
    // the cell itself stays beside the logo column.
    private static void ComposeAgencyTextInCell(Cell cell, AgencySettingsModel agency)
    {
        bool first = true;

        Paragraph NextParagraph()
        {
            var p = first ? cell.Paragraphs[0] : cell.InsertParagraph();
            first = false;
            return p;
        }

        if (!string.IsNullOrWhiteSpace(agency.AgencyName))
            NextParagraph().Append(agency.AgencyName).FontSize(16).Bold();

        if (!string.IsNullOrWhiteSpace(agency.Address))
            NextParagraph().Append(agency.Address).FontSize(9).Color(Color.Gray);

        var contactParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(agency.Phone)) contactParts.Add(agency.Phone);
        if (!string.IsNullOrWhiteSpace(agency.Email)) contactParts.Add(agency.Email);

        if (contactParts.Count > 0)
            NextParagraph().Append(string.Join("  |  ", contactParts)).FontSize(9).Color(Color.Gray);
    }

    // No-logo case: agency text goes straight into the document body as
    // top-level paragraphs (no table needed at all, since there's no
    // second column to sit beside).
    private static void ComposeAgencyTextTopLevel(DocX document, AgencySettingsModel agency)
    {
        if (!string.IsNullOrWhiteSpace(agency.AgencyName))
        {
            document.InsertParagraph(agency.AgencyName).FontSize(16).Bold();
        }

        if (!string.IsNullOrWhiteSpace(agency.Address))
        {
            document.InsertParagraph(agency.Address).FontSize(9).Color(Color.Gray);
        }

        var contactParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(agency.Phone)) contactParts.Add(agency.Phone);
        if (!string.IsNullOrWhiteSpace(agency.Email)) contactParts.Add(agency.Email);

        if (contactParts.Count > 0)
        {
            document.InsertParagraph(string.Join("  |  ", contactParts)).FontSize(9).Color(Color.Gray);
        }
    }

    private static void ComposePassengers(DocX document, BookingModel booking)
    {
        var headerLine = document.InsertParagraph();
        headerLine.Append($"PNR: {booking.PNR}").FontSize(18).Bold();
        headerLine.Append("     ").Append($"[{BookingStatusHelper.GetStatus(booking)}]")
            .FontSize(11).Bold().Color(Color.DarkBlue);

        document.InsertParagraph($"Created: {booking.CreatedDate:dd MMM yyyy}")
            .FontSize(9).Color(Color.Gray);

        SectionTitle(document, "Passengers");

        var table = document.AddTable(booking.Passengers.Count + 1, 4);
        table.Design = TableDesign.LightGridAccent1;

        table.Rows[0].Cells[0].Paragraphs[0].Append("Name").Bold();
        table.Rows[0].Cells[1].Paragraphs[0].Append("Type").Bold();
        table.Rows[0].Cells[2].Paragraphs[0].Append("Ticket Number").Bold();
        table.Rows[0].Cells[3].Paragraphs[0].Append("Frequent Flyer").Bold();

        for (int i = 0; i < booking.Passengers.Count; i++)
        {
            var passenger = booking.Passengers[i];
            table.Rows[i + 1].Cells[0].Paragraphs[0].Append(passenger.FullName);
            table.Rows[i + 1].Cells[1].Paragraphs[0].Append(passenger.PassengerType);
            table.Rows[i + 1].Cells[2].Paragraphs[0].Append(passenger.TicketNumber);
            table.Rows[i + 1].Cells[3].Paragraphs[0].Append(passenger.FrequentFlyerNumber);
        }

        document.InsertTable(table);
        document.InsertParagraph().SpacingAfter(10);
    }

    private static void ComposeFlights(
        DocX document,
        BookingModel booking,
        Dictionary<string, string> airlineLogoPaths)
    {
        SectionTitle(document, "Flight Itinerary");

        bool shownOutboundHeading = false;
        bool shownReturnHeading = false;
        bool inReturnJourney = false;

        foreach (var segment in booking.Segments)
        {
            if (segment.IsFirstReturnSegment)
            {
                inReturnJourney = true;
            }

            if (!inReturnJourney && !shownOutboundHeading)
            {
                document.InsertParagraph("Outbound").FontSize(11).Bold().Color(Color.DarkBlue)
                    .SpacingBefore(6);
                shownOutboundHeading = true;
            }
            else if (inReturnJourney && !shownReturnHeading)
            {
                document.InsertParagraph("Return").FontSize(11).Bold().Color(Color.DarkBlue)
                    .SpacingBefore(10);
                shownReturnHeading = true;
            }

            var airlineCode = segment.MarketingAirline?
                .Split('-', 2)[0].Trim().ToUpperInvariant() ?? "";

            var logoPath = airlineLogoPaths.TryGetValue(
                airlineCode, out var path)
                ? path
                : null;

            // Airline + flight number + class - own row above the card.
            var flightLine = document.InsertParagraph();
            flightLine.SpacingBefore(6);

            if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
            {
                var image = document.AddImage(logoPath);
                var picture = image.CreatePicture(20, 20);
                flightLine.AppendPicture(picture);
                flightLine.Append("  ");
            }

            flightLine.Append($"{segment.MarketingAirline} {segment.FlightNumber}").Bold();
            flightLine.Append("   ").Append(segment.DisplayBookingClass).FontSize(9);

            // The actual "card" - a 3-column bordered table, matching the
            // PDF's Departure | Duration/Aircraft | Arrival row layout,
            // instead of everything squeezed onto single lines of plain
            // text. TableGrid gives visible borders on all sides
            // including between the 3 columns - a real, if imperfect,
            // match for PDF's card look (PDF has an outer border only,
            // no internal grid lines; Word's simplest genuinely-bordered
            // table style always includes internal lines too).
            var cardTable = document.AddTable(1, 3);
            cardTable.Design = TableDesign.TableGrid;
            cardTable.AutoFit = AutoFit.Contents;

            var depCell = cardTable.Rows[0].Cells[0];
            var depP = depCell.Paragraphs[0];
            depP.Append(segment.FromAirport).Bold().FontSize(13);
            if (!string.IsNullOrWhiteSpace(segment.FromCountry))
                depP.Append($" ({segment.FromCountry})").FontSize(9).Color(Color.Gray);
            if (!string.IsNullOrWhiteSpace(segment.FromAirportName))
                depCell.InsertParagraph(segment.FromAirportName).FontSize(8).Color(Color.Gray);
            depCell.InsertParagraph($"{segment.DepartureTime:dd MMM yyyy HH:mm}").FontSize(9);
            if (!string.IsNullOrWhiteSpace(segment.DepartureTerminal))
                depCell.InsertParagraph($"Terminal {segment.DepartureTerminal}").FontSize(8).Color(Color.Gray);

            var midCell = cardTable.Rows[0].Cells[1];
            midCell.Paragraphs[0].Append(segment.DisplayDuration).FontSize(8).Color(Color.Gray)
                .Alignment = Alignment.center;
            midCell.InsertParagraph("→").FontSize(14).Alignment = Alignment.center;
            if (!string.IsNullOrWhiteSpace(segment.Aircraft))
                midCell.InsertParagraph(segment.Aircraft).FontSize(8).Color(Color.Gray)
                    .Alignment = Alignment.center;

            var arrCell = cardTable.Rows[0].Cells[2];
            var arrP = arrCell.Paragraphs[0];
            arrP.Append(segment.ToAirport).Bold().FontSize(13);
            if (!string.IsNullOrWhiteSpace(segment.ToCountry))
                arrP.Append($" ({segment.ToCountry})").FontSize(9).Color(Color.Gray);
            if (!string.IsNullOrWhiteSpace(segment.ToAirportName))
                arrCell.InsertParagraph(segment.ToAirportName).FontSize(8).Color(Color.Gray);
            arrCell.InsertParagraph($"{segment.ArrivalTime:dd MMM yyyy HH:mm}").FontSize(9);
            if (!string.IsNullOrWhiteSpace(segment.ArrivalTerminal))
                arrCell.InsertParagraph($"Terminal {segment.ArrivalTerminal}").FontSize(8).Color(Color.Gray);

            document.InsertTable(cardTable);

            if (segment.IsConnection)
            {
                var layoverPlace = string.IsNullOrWhiteSpace(segment.ToCity)
                    ? segment.ToAirport
                    : $"{segment.ToCity} ({segment.ToAirport})";

                document.InsertParagraph(
                    $"Layover in {layoverPlace}: {segment.LayoverDuration.Hours}h {segment.LayoverDuration.Minutes}m")
                    .FontSize(8).Color(Color.DarkOrange);
            }

            document.InsertParagraph().SpacingAfter(8);
        }
    }

    private static void ComposeTickets(DocX document, BookingModel booking)
    {
        SectionTitle(document, "E-Ticket Details");

        var groupedTickets = booking.Tickets
            .GroupBy(t => t.TicketNumber)
            .Select(g => new
            {
                TicketNumber = g.Key,
                PassengerName = ResolveDisplayName(g.First().PassengerName, booking),
                Seats = string.Join(", ",
                    g.Select(t => t.SeatNumber)
                     .Where(s => !string.IsNullOrWhiteSpace(s))
                     .Distinct()),
                Baggage = string.Join(", ",
                    g.Select(t => t.DisplayBaggage)
                     .Where(b => !string.IsNullOrWhiteSpace(b))
                     .Distinct())
            })
            .ToList();

        var table = document.AddTable(groupedTickets.Count + 1, 4);
        table.Design = TableDesign.LightGridAccent1;

        string[] headers = { "Ticket Number", "Passenger", "Seat", "Baggage" };
        for (int c = 0; c < headers.Length; c++)
            table.Rows[0].Cells[c].Paragraphs[0].Append(headers[c]).Bold();

        for (int i = 0; i < groupedTickets.Count; i++)
        {
            var ticket = groupedTickets[i];
            table.Rows[i + 1].Cells[0].Paragraphs[0].Append(ticket.TicketNumber);
            table.Rows[i + 1].Cells[1].Paragraphs[0].Append(ticket.PassengerName);
            table.Rows[i + 1].Cells[2].Paragraphs[0].Append(ticket.Seats);
            table.Rows[i + 1].Cells[3].Paragraphs[0].Append(ticket.Baggage);
        }

        document.InsertTable(table);

        var meals = booking.Segments
            .Where(s => !string.IsNullOrWhiteSpace(s.MealCode))
            .Select(s => $"{s.DisplayFlight}: {s.MealCode}")
            .Distinct()
            .ToList();

        if (meals.Count > 0)
        {
            document.InsertParagraph("Meals").Bold().FontSize(9);
            document.InsertParagraph(string.Join("  •  ", meals)).FontSize(9);
        }

        if (booking.Emds.Count > 0)
        {
            document.InsertParagraph().SpacingAfter(8);
            SectionTitle(document, "Ancillary Services");

            var emdTable = document.AddTable(booking.Emds.Count + 1, 5);
            emdTable.Design = TableDesign.LightGridAccent1;

            string[] emdHeaders = { "EMD", "Type", "Passenger", "Description", "Status" };
            for (int c = 0; c < emdHeaders.Length; c++)
                emdTable.Rows[0].Cells[c].Paragraphs[0].Append(emdHeaders[c]).Bold();

            for (int i = 0; i < booking.Emds.Count; i++)
            {
                var emd = booking.Emds[i];
                emdTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(emd.EmdNumber);
                emdTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(emd.Type);
                emdTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(ResolveDisplayName(emd.PassengerName, booking));
                emdTable.Rows[i + 1].Cells[3].Paragraphs[0].Append(emd.Description);
                emdTable.Rows[i + 1].Cells[4].Paragraphs[0].Append(emd.Status);
            }

            document.InsertTable(emdTable);
        }

        document.InsertParagraph().SpacingAfter(10);
    }

    private static void ComposeFare(DocX document, BookingModel booking)
    {
        SectionTitle(document, "Fare Summary");

        FareRow(document, "Base Fare", booking.Fare.BaseFare, booking.Fare.Currency);
        FareRow(document, "Taxes", booking.Fare.Taxes, booking.Fare.Currency);
        FareRow(document, "Service Charge", booking.Fare.ServiceCharge, booking.Fare.Currency);

        document.InsertParagraph().InsertHorizontalLine(HorizontalBorderPosition.bottom, BorderStyle.Tcbs_single, 6, 1, Color.LightGray);

        var totalLine = document.InsertParagraph();
        totalLine.Append("Total Fare: ").Bold();
        totalLine.Append(booking.Fare.DisplayTotal).Bold().FontSize(12);
    }

    private static void FareRow(DocX document, string label, decimal value, string currency)
    {
        document.InsertParagraph($"{label}: {currency} {value:N2}").FontSize(10);
    }

    private static string ResolveDisplayName(string rawPassengerName, BookingModel booking)
    {
        if (string.IsNullOrWhiteSpace(rawPassengerName))
            return rawPassengerName;

        var surname = rawPassengerName.Split('/').FirstOrDefault()?.Trim();

        if (string.IsNullOrWhiteSpace(surname))
            return rawPassengerName;

        var match = booking.Passengers.FirstOrDefault(p =>
            !string.IsNullOrWhiteSpace(p.LastName) &&
            surname.Equals(p.LastName, StringComparison.OrdinalIgnoreCase));

        return match?.FullName ?? rawPassengerName;
    }

    private static void SectionTitle(DocX document, string title)
    {
        document.InsertParagraph(title).FontSize(13).Bold().Color(Color.DarkBlue)
            .SpacingBefore(10).SpacingAfter(6);
    }
}