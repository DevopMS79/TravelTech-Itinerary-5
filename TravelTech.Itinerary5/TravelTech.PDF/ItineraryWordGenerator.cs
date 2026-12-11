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

        // Match the PDF page geometry: A4 with compact/narrow margins.
        // PDF generator uses 30pt margins, which is approximately 0.42in.
        // Use the same compact geometry in Word so the two outputs line up.
        // This is slightly tighter than Word's named Narrow preset (0.50in)
        // but matches the actual PDF margin used by QuestPDF.
        // ============================================================
        // Page setup: A4 with narrow margins matching the PDF
        // ============================================================

        document.PageWidth = 595.28f;
        document.PageHeight = 841.89f;

        document.MarginTop = 30f;
        document.MarginBottom = 30f;
        document.MarginLeft = 30f;
        document.MarginRight = 30f;

        // ============================================================
        // 1. Top: Logo and Agency Details
        // ============================================================
        ComposeHeader(document, agency);

        //document.InsertParagraph().SpacingAfter(4);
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
        if (options.ShowFare && options.HasFareContent(booking))
        {
            ComposeFare(document, booking, options);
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
            // ========================================================
            // Header layout
            // A4 page with 30pt margins = 535.28pt usable width.
            //
            // Logo on the RIGHT:
            //   Agency details = 420pt
            //   Logo area      = 115pt
            //
            // The logo paragraph is explicitly right-aligned so the
            // image reaches the far-right side of the page.
            // ========================================================

            var headerTable = document.AddTable(1, 2);

            headerTable.Design = TableDesign.None;
            headerTable.AutoFit = AutoFit.Fixed;

            int logoColumn =
                agency.LogoAlignment == LogoAlignment.Right ? 1 : 0;

            int textColumn =
                logoColumn == 0 ? 1 : 0;

            // Full usable A4 width:
            // 595.28pt - 30pt left - 30pt right = 535.28pt
            //
            // Give the agency details most of the space and reserve
            // a compact area for the logo.
            headerTable.Rows[0].Cells[textColumn].Width = 420;
            headerTable.Rows[0].Cells[logoColumn].Width = 300;

            var logoCell =
                headerTable.Rows[0].Cells[logoColumn];

            var logoParagraph =
                logoCell.Paragraphs[0];

            // IMPORTANT:
            // Push the logo all the way to the right edge.
            logoParagraph.Alignment = Alignment.right;

            var image =
                document.AddImage(agency.LogoFilePath);

            var picture =
                image.CreatePicture(80, 200);

            logoParagraph.AppendPicture(picture);

            ComposeAgencyTextInCell(
                headerTable.Rows[0].Cells[textColumn],
                agency,
                agency.LogoAlignment == LogoAlignment.Left);

            document.InsertTable(headerTable);
            //document.InsertParagraph().SpacingAfter(4);
        }
        else
        {
            ComposeAgencyTextTopLevel(document, agency);
        }

        document.InsertParagraph()
            .InsertHorizontalLine(
                HorizontalBorderPosition.bottom,
                BorderStyle.Tcbs_single,
                6,
                1,
                Color.LightGray);
    }

    // With-logo case: agency text lines go into the table cell alongside
    // the logo. A cell can hold multiple paragraphs - InsertParagraph on
    // the cell stacks each new line vertically within that cell, while
    // the cell itself stays beside the logo column.
    private static void ComposeAgencyTextInCell(
        Cell cell,
        AgencySettingsModel agency,
        bool alignRight)
    {
        bool first = true;

        Paragraph NextParagraph()
        {
            var p = first ? cell.Paragraphs[0] : cell.InsertParagraph();
            first = false;

            if (alignRight)
                p.Alignment = Alignment.right;

            return p;
        }

        if (!string.IsNullOrWhiteSpace(agency.AgencyName))
            NextParagraph().Append(agency.AgencyName).FontSize(16).Bold();

        if (!string.IsNullOrWhiteSpace(agency.Address))
            NextParagraph().Append(agency.Address).FontSize(9).Color(Color.Gray);

        var contactParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(agency.Phone))
            contactParts.Add(agency.Phone);

        if (!string.IsNullOrWhiteSpace(agency.Email))
            contactParts.Add(agency.Email);

        if (contactParts.Count > 0)
            NextParagraph().Append(string.Join("  |  ", contactParts))
                .FontSize(9).Color(Color.Gray);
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
        // ============================================================
        // PNR + Status
        // Match PDF layout:
        // PNR on the left, status box on the far right.
        // ============================================================

        var pnrTable = document.AddTable(1, 2);
        pnrTable.Design = TableDesign.None;
        pnrTable.AutoFit = AutoFit.Fixed;

        // A4 width 595.28pt - 30pt left - 30pt right
        // = 535.28pt usable width.
        //
        // PDF uses a 120pt status area.
        pnrTable.Rows[0].Cells[0].Width = 415.28f;
        pnrTable.Rows[0].Cells[1].Width = 120f;

        // PNR on the left
        var pnrParagraph =
            pnrTable.Rows[0].Cells[0].Paragraphs[0];

        pnrParagraph
            .Append($"PNR: {booking.PNR}")
            .FontSize(14)
            .Bold();

        // Status on the far right
        var statusParagraph =
            pnrTable.Rows[0].Cells[1].Paragraphs[0];

        statusParagraph.Alignment = Alignment.right;

        statusParagraph
            .Append(BookingStatusHelper.GetStatus(booking))
            .FontSize(11)
            .Bold()
            .Color(Color.DarkBlue);

        document.InsertTable(pnrTable);

        document.InsertParagraph(
            $"Created: {booking.CreatedDate:dd MMM yyyy}")
            .FontSize(9)
            .Color(Color.Gray);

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
        document.InsertParagraph().SpacingAfter(4);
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

            // ========================================================
            // Journey heading
            // ========================================================

            if (!inReturnJourney && !shownOutboundHeading)
            {
                document.InsertParagraph("Outbound")
                    .FontSize(11)
                    .Bold()
                    .Color(Color.DarkBlue)
                    .SpacingBefore(6);

                shownOutboundHeading = true;
            }
            else if (inReturnJourney && !shownReturnHeading)
            {
                document.InsertParagraph("Return")
                    .FontSize(11)
                    .Bold()
                    .Color(Color.DarkBlue)
                    .SpacingBefore(10);

                shownReturnHeading = true;
            }

            // ========================================================
            // Layover (shown BEFORE this segment's own card, since a
            // layover happens at this segment's departure airport - it's
            // where the previous flight landed and this one is now
            // departing from after the wait. Matches the live UI's
            // BookingWorkspaceView.LoadBooking exactly, which inserts
            // LayoverControl before the flight card for the same reason.)
            // ========================================================

            if (segment.IsConnection)
            {
                var layoverPlace =
                    string.IsNullOrWhiteSpace(
                        segment.FromCity)
                        ? segment.FromAirport
                        : $"{segment.FromCity} ({segment.FromAirport})";

                var durationText = segment.IsStopover
                    ? $"{segment.LayoverDuration.Days}d " +
                      $"{segment.LayoverDuration.Hours}h " +
                      $"{segment.LayoverDuration.Minutes}m"
                    : $"{(int)segment.LayoverDuration.TotalHours}h " +
                      $"{segment.LayoverDuration.Minutes}m";

                var connectionType = segment.IsStopover
                    ? "Stopover"
                    : "Layover";

                document.InsertParagraph(
                    $"{connectionType} in {layoverPlace}: {durationText}")
                    .FontSize(12)
                    .Bold()
                    .Color(Color.DarkOrange)
                    .Alignment = Alignment.center;
            }

            // ========================================================
            // Airline logo
            // ========================================================

            var airlineCode = segment.MarketingAirline?
                .Split('-', 2)[0]
                .Trim()
                .ToUpperInvariant() ?? "";

            var logoPath =
                airlineLogoPaths.TryGetValue(
                    airlineCode,
                    out var path)
                    ? path
                    : null;

            // ========================================================
            // Flight Card
            //
            // Row 0:
            //   Airline / Flight | empty | Booking Class
            //
            // Row 1:
            //   Departure        | Duration/Aircraft | Arrival
            //
            // All cells are vertically centered.
            // ========================================================

            var cardTable = document.AddTable(2, 3);

            cardTable.Design = TableDesign.TableGrid;
            cardTable.AutoFit = AutoFit.Fixed;

            // A4 = 595.28pt
            // 30pt left + 30pt right margins
            // Available width = 535.28pt
            //
            // Keep the card inside the available page width.
            cardTable.SetWidths(
                new float[]
                {
                205f,   // Departure / Airline
                115f,   // Duration / Aircraft
                215f    // Arrival / Booking Class
                },
                true);

            // ========================================================
            // CELL ALIGNMENT
            //
            // This is actual CELL vertical alignment, not paragraph
            // alignment.
            // ========================================================

            foreach (var row in cardTable.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    cell.VerticalAlignment =
                        VerticalAlignment.Center;
                }
            }

            // ========================================================
            // TOP LEFT CELL
            // Airline logo + airline + flight number
            // ========================================================

            var airlineCell =
                cardTable.Rows[0].Cells[0];

            // Ensure this particular cell is vertically centered
            airlineCell.VerticalAlignment = VerticalAlignment.Center;

            var airlineParagraph =
                airlineCell.Paragraphs[0];

            airlineParagraph.Alignment =
                Alignment.left;


            if (!string.IsNullOrWhiteSpace(logoPath) &&
                File.Exists(logoPath))
            {
                var image =
                    document.AddImage(logoPath);

                var picture =
                    image.CreatePicture(20, 20);

                airlineParagraph.AppendPicture(picture);
                airlineParagraph.Append("  ");
                airlineCell.VerticalAlignment = VerticalAlignment.Center;
            }

            airlineParagraph
                .Append(
                    $"{segment.MarketingAirline} {segment.FlightNumber}")
                .Bold();


            // ========================================================
            // TOP MIDDLE CELL
            // Intentionally empty
            // ========================================================

            var topMiddleCell =
                cardTable.Rows[0].Cells[1];

            topMiddleCell
                .Paragraphs[0]
                .Append("");

            // ========================================================
            // TOP RIGHT CELL
            // Booking Class
            // ========================================================

            var classCell =
                cardTable.Rows[0].Cells[2];

            // Ensure cell content is vertically centered
            classCell.VerticalAlignment = VerticalAlignment.Center;

            var classParagraph =
                classCell.Paragraphs[0];

            classParagraph.Alignment =
                Alignment.right;

            classParagraph
                .Append(segment.DisplayBookingClass)
                .FontSize(9);

            // ========================================================
            // BOTTOM LEFT CELL
            // Departure
            // ========================================================

            var depCell =
                cardTable.Rows[1].Cells[0];

            var depParagraph =
                depCell.Paragraphs[0];

            depParagraph.Alignment =
                Alignment.left;

            depParagraph
                .Append(segment.FromAirport)
                .Bold()
                .FontSize(13);

            if (!string.IsNullOrWhiteSpace(
                    segment.FromCountry))
            {
                depParagraph
                    .Append(
                        $" ({segment.FromCountry})")
                    .FontSize(9)
                    .Color(Color.Gray);
            }

            if (!string.IsNullOrWhiteSpace(
                    segment.FromAirportName))
            {
                var airportName =
                    depCell.InsertParagraph(
                        segment.FromAirportName);

                airportName
                    .FontSize(8)
                    .Color(Color.Gray)
                    .Alignment = Alignment.left;
            }

            if (!string.IsNullOrWhiteSpace(
                    segment.DepartureTerminal))
            {
                var terminal =
                    depCell.InsertParagraph(
                        $"Terminal {segment.DepartureTerminal}");

                terminal
                    .FontSize(8)
                    .Color(Color.Gray)
                    .Alignment = Alignment.left;
            }

            var departureDate =
                depCell.InsertParagraph(
                    $"{segment.DepartureTime:ddd, dd MMM yyyy HH:mm}");

            departureDate
                .FontSize(12)
                .Bold()
                .Alignment = Alignment.left;

            // ========================================================
            // BOTTOM MIDDLE CELL
            // Duration + Arrow + Aircraft
            // ========================================================

            var midCell =
                cardTable.Rows[1].Cells[1];

            var durationParagraph =
                midCell.Paragraphs[0];

            durationParagraph.Alignment =
                Alignment.center;

            durationParagraph
                .Append(segment.DisplayDuration)
                .FontSize(8)
                .Color(Color.Gray);

            var arrowParagraph =
                midCell.InsertParagraph("→");

            arrowParagraph
                .FontSize(14)
                .Alignment = Alignment.center;

            if (!string.IsNullOrWhiteSpace(
                    segment.Aircraft))
            {
                var aircraftParagraph =
                    midCell.InsertParagraph(
                        segment.Aircraft);

                aircraftParagraph
                    .FontSize(8)
                    .Color(Color.Gray)
                    .Alignment = Alignment.center;
            }

            // ========================================================
            // BOTTOM RIGHT CELL
            // Arrival
            //
            // Content remains right aligned so that the final text
            // finishes exactly at the right edge of the flight card.
            // ========================================================

            var arrCell =
                cardTable.Rows[1].Cells[2];

            var arrParagraph =
                arrCell.Paragraphs[0];

            arrParagraph.Alignment =
                Alignment.right;

            arrParagraph
                .Append(segment.ToAirport)
                .Bold()
                .FontSize(13);

            if (!string.IsNullOrWhiteSpace(
                    segment.ToCountry))
            {
                arrParagraph
                    .Append(
                        $" ({segment.ToCountry})")
                    .FontSize(9)
                    .Color(Color.Gray);
            }

            if (!string.IsNullOrWhiteSpace(
                    segment.ToAirportName))
            {
                var airportName =
                    arrCell.InsertParagraph(
                        segment.ToAirportName);

                airportName
                    .FontSize(8)
                    .Color(Color.Gray)
                    .Alignment = Alignment.right;
            }

            if (!string.IsNullOrWhiteSpace(
                    segment.ArrivalTerminal))
            {
                var terminal =
                    arrCell.InsertParagraph(
                        $"Terminal {segment.ArrivalTerminal}");

                terminal
                    .FontSize(8)
                    .Color(Color.Gray)
                    .Alignment = Alignment.right;
            }

            var arrivalDate =
                arrCell.InsertParagraph(
                    $"{segment.ArrivalTime:ddd, dd MMM yyyy HH:mm}");

            arrivalDate
                .FontSize(12)
                .Bold()
                .Alignment = Alignment.right;

            // ========================================================
            // Prevent this card's table from splitting across a page
            // boundary. Confirmed via Xceed's own release notes:
            // paragraph.KeepWithNextParagraph() inside table cells is the
            // documented mechanism for keeping a table's rows together
            // across pages - same root cause as the PDF generator's
            // missing-terminal bug (QuestPDF's Column silently splits
            // children across pages by default; Word tables do the same
            // unless told otherwise). Applied to every paragraph in every
            // cell except the very last one in the whole table, since the
            // last paragraph has nothing after it to be kept with.
            // ========================================================

            var allCells = cardTable.Rows
                .SelectMany(r => r.Cells)
                .ToList();

            for (int cellIndex = 0; cellIndex < allCells.Count; cellIndex++)
            {
                var paragraphs = allCells[cellIndex].Paragraphs;

                for (int paraIndex = 0; paraIndex < paragraphs.Count; paraIndex++)
                {
                    bool isVeryLastParagraph =
                        cellIndex == allCells.Count - 1 &&
                        paraIndex == paragraphs.Count - 1;

                    if (!isVeryLastParagraph)
                    {
                        paragraphs[paraIndex].KeepWithNextParagraph();
                    }
                }
            }

            // ========================================================
            // Insert complete flight card
            // ========================================================

            document.InsertTable(cardTable);

            //document.InsertParagraph()
            //    .SpacingAfter(0)
            //    .SpacingBefore(0);            

            //document.InsertParagraph()
            //    .SpacingAfter(0);

        }
    }

    private static void ComposeTickets(DocX document, BookingModel booking)
    {
        SectionTitle(document, "E-Ticket Details");

        var mealCodes = new[] { "VGML", "AVML", "BLML", "CHML", "DBML", "FPML", "GFML",
            "HNML", "JNML", "KSML", "LCML", "LFML", "LSML", "MOML", "NLML", "RVML",
            "SFML", "VJML", "VLML", "VOML", "BBML", "PRML" };

        var wheelchairCodes = new[] { "WCHR", "WCHS", "WCHC", "WCBD", "WCBW", "WCMP" };

        var groupedTickets = booking.Tickets
            .GroupBy(t => t.TicketNumber)
            .Select(g =>
            {
                var resolvedName = ResolveDisplayName(g.First().PassengerName, booking);

                var passengerServices = booking.Services
                    .Where(s => ResolveDisplayName(s.PassengerName, booking) == resolvedName)
                    .ToList();

                return new
                {
                    TicketNumber = g.Key,
                    PassengerName = resolvedName,
                    Seats = string.Join(", ",
                        g.Select(t => t.SeatNumber)
                         .Where(s => !string.IsNullOrWhiteSpace(s))
                         .Distinct()),
                    Baggage = string.Join(", ",
                        g.Select(t => t.DisplayBaggage)
                         .Where(b => !string.IsNullOrWhiteSpace(b))
                         .Distinct()),
                    Meal = string.Join(", ",
                        passengerServices
                            .Where(s => mealCodes.Contains(s.Code?.ToUpperInvariant()))
                            .Select(s => s.Code)
                            .Distinct()),
                    Wheelchair = string.Join(", ",
                        passengerServices
                            .Where(s => wheelchairCodes.Contains(s.Code?.ToUpperInvariant()))
                            .Select(s => s.Code)
                            .Distinct())
                };
            })
            .ToList();

        var table = document.AddTable(groupedTickets.Count + 1, 6);
        table.Design = TableDesign.LightGridAccent1;
        table.AutoFit = AutoFit.Fixed;

        table.SetWidths(
            new float[]
            {
                120f,  // Ticket Number
                193f,  // Passenger
                50f,   // Seat
                50f,   // Meal
                62f,   // Wheelchair
                60f    // Baggage
            },
            true);

        string[] headers = { "Ticket Number", "Passenger", "Seat", "Meal", "Wheelchair", "Baggage" };
        for (int c = 0; c < headers.Length; c++)
            table.Rows[0].Cells[c].Paragraphs[0].Append(headers[c]).Bold();

        for (int i = 0; i < groupedTickets.Count; i++)
        {
            var ticket = groupedTickets[i];
            table.Rows[i + 1].Cells[0].Paragraphs[0].Append(ticket.TicketNumber);
            table.Rows[i + 1].Cells[1].Paragraphs[0].Append(ticket.PassengerName);
            table.Rows[i + 1].Cells[2].Paragraphs[0].Append(ticket.Seats);
            table.Rows[i + 1].Cells[3].Paragraphs[0].Append(ticket.Meal);
            table.Rows[i + 1].Cells[4].Paragraphs[0].Append(ticket.Wheelchair);
            table.Rows[i + 1].Cells[5].Paragraphs[0].Append(ticket.Baggage);
        }

        document.InsertTable(table);

        if (booking.Emds.Count > 0)
        {
            document.InsertParagraph().SpacingAfter(8);
            SectionTitle(document, "Ancillary Services");

            var emdTable = document.AddTable(booking.Emds.Count + 1, 5);
            emdTable.Design = TableDesign.LightGridAccent1;
            emdTable.AutoFit = AutoFit.Fixed;

            string[] emdHeaders = { "EMD", "Type", "Passenger", "Description", "Status" };
            for (int c = 0; c < emdHeaders.Length; c++)
                emdTable.Rows[0].Cells[c].Paragraphs[0].Append(emdHeaders[c]).Bold();

            for (int i = 0; i < booking.Emds.Count; i++)
            {
                var emd = booking.Emds[i];
                emdTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(emd.EmdNumber);
                emdTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(emd.Type)
                    ;
                emdTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(ResolveDisplayName(emd.PassengerName, booking));
                emdTable.Rows[i + 1].Cells[3].Paragraphs[0].Append(emd.Description);
                emdTable.Rows[i + 1].Cells[4].Paragraphs[0].Append(emd.Status);
            }

            document.InsertTable(emdTable);
        }

        document.InsertParagraph().SpacingAfter(4);
    }

    private static void ComposeFare(
        DocX document, BookingModel booking, ItineraryPdfOptions options)
    {
        SectionTitle(document, "Fare Summary");

        var markupAmount = options.CalculateMarkupAmount(booking.Fare.TotalFare);
        var finalTotal = booking.Fare.TotalFare + markupAmount;

        // Only the lines ticked in Settings > Fare Display are printed:
        // (Base Fare) + (Taxes) + (one row per tax code) + (Service
        // Charges, if editing on) + (divider + Total).
        var taxLines = booking.Fare.TaxBreakdown.Where(_ => options.ShowTaxBreakdown).ToList();
        var showServiceCharges = options.AllowFareEditing && options.ShowServiceCharges;

        var lineItemCount =
            (options.ShowBaseFare ? 1 : 0) +
            (options.ShowTaxes ? 1 : 0) +
            taxLines.Count +
            (showServiceCharges ? 1 : 0);

        var hasLinesAbove = lineItemCount > 0;

        // Total row, plus a divider above it only if something is above it.
        var totalRows = lineItemCount + (options.ShowSellingFare ? (hasLinesAbove ? 2 : 1) : 0);

        var fareTable = document.AddTable(totalRows, 2);
        fareTable.Design = TableDesign.None;
        fareTable.AutoFit = AutoFit.ColumnWidth;

        for (int r = 0; r < totalRows; r++)
        {
            fareTable.Rows[r].Cells[0].Width = 415.28f;
            fareTable.Rows[r].Cells[1].Width = 120;
        }

        int currentRow = 0;

        // Original PNR fare - never modified, always shown exactly as
        // Travelport returned it.
        if (options.ShowBaseFare)
            FareRow(fareTable, currentRow++, "Base Fare", booking.Fare.BaseFare, booking.Fare.Currency);

        if (options.ShowTaxes)
            FareRow(fareTable, currentRow++, "Taxes", booking.Fare.Taxes, booking.Fare.Currency);

        // Individual tax code breakdown - indented/smaller, same idea as the
        // PDF generator's version.
        foreach (var tax in taxLines)
        {
            var codeParagraph = fareTable.Rows[currentRow].Cells[0].Paragraphs[0];
            codeParagraph.Append("    " + tax.Code).FontSize(8).Color(Color.Gray);

            var amountParagraph = fareTable.Rows[currentRow].Cells[1].Paragraphs[0];
            amountParagraph.Append($"{booking.Fare.Currency} {tax.Amount:N2}").FontSize(8).Color(Color.Gray);
            amountParagraph.Alignment = Alignment.right;

            currentRow++;
        }

        // Markup shown as a line item in the same running addition as
        // Base Fare/Taxes, not as a separate block after an
        // already-finalized Total - breakdown reads as Base + Taxes +
        // Markup = Selling Fare, all in one sum.
        if (showServiceCharges)
        {
            var markupLabel = options.MarkupType == MarkupType.Percentage
                ? $"Service Charges ({options.MarkupValue:0.##}%)"
                : "Service Charges";

            FareRow(fareTable, currentRow++, markupLabel, markupAmount, booking.Fare.Currency);
        }

        if (options.ShowSellingFare)
        {
            if (hasLinesAbove)
            {
                fareTable.Rows[currentRow].MergeCells(0, 1);
                fareTable.Rows[currentRow].Cells[0].Paragraphs[0]
                    .InsertHorizontalLine(HorizontalBorderPosition.bottom, BorderStyle.Tcbs_single, 6, 1, Color.LightGray);
                currentRow++;
            }

            var totalLabel = options.AllowFareEditing ? "Selling Fare" : "Total Fare";
            var totalColor = options.AllowFareEditing ? Color.DarkBlue : Color.Black;

            fareTable.Rows[currentRow].Cells[0].Paragraphs[0]
                .Append(totalLabel).Bold().Color(totalColor);
            var totalValueParagraph = fareTable.Rows[currentRow].Cells[1].Paragraphs[0];
            totalValueParagraph.Append($"{booking.Fare.Currency} {finalTotal:N2}")
                .Bold().FontSize(12).Color(totalColor);
            totalValueParagraph.Alignment = Alignment.right;
        }

        // Single outer border, no internal grid lines - matches PDF's
        // plain bordered box (no dividers between individual rows).
        var outerBorder = new Xceed.Document.NET.Border(
            BorderStyle.Tcbs_single, BorderSize.one, 0, Color.LightGray);

        fareTable.SetBorder(TableBorderType.Top, outerBorder);
        fareTable.SetBorder(TableBorderType.Bottom, outerBorder);
        fareTable.SetBorder(TableBorderType.Left, outerBorder);
        fareTable.SetBorder(TableBorderType.Right, outerBorder);
        fareTable.SetBorder(TableBorderType.InsideH, new Xceed.Document.NET.Border(BorderStyle.Tcbs_none, BorderSize.one, 0, Color.White));
        fareTable.SetBorder(TableBorderType.InsideV, new Xceed.Document.NET.Border(BorderStyle.Tcbs_none, BorderSize.one, 0, Color.White));

        document.InsertTable(fareTable);
    }

    private static void FareRow(Table table, int rowIndex, string label, decimal value, string currency)
    {
        table.Rows[rowIndex].Cells[0].Paragraphs[0].Append(label).FontSize(10);
        var valueParagraph = table.Rows[rowIndex].Cells[1].Paragraphs[0];
        valueParagraph.Append($"{currency} {value:N2}").FontSize(10);
        valueParagraph.Alignment = Alignment.right;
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
        document.InsertParagraph(title).FontSize(13).Bold().Color(Color.FromArgb(46, 134, 193))
            .SpacingBefore(6).SpacingAfter(3);
    }
}