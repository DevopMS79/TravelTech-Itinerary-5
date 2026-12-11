using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;

namespace TravelTech.PDF;

public class ItineraryPdfOptions
{
    public bool ShowFare { get; set; } = true;

    public bool AllowFareEditing { get; set; }

    public MarkupType MarkupType { get; set; } = MarkupType.FixedAmount;

    public decimal MarkupValue { get; set; }

    // Which fare lines to print (set from Settings > Fare Display).
    public bool ShowBaseFare { get; set; } = true;

    public bool ShowTaxes { get; set; } = true;

    public bool ShowTaxBreakdown { get; set; } = true;

    public bool ShowServiceCharges { get; set; } = true;

    public bool ShowSellingFare { get; set; } = true;

    // True when at least one line sits above the final total.
    public bool HasFareLinesAboveTotal(BookingModel booking) =>
        ShowBaseFare ||
        ShowTaxes ||
        (ShowTaxBreakdown && booking.Fare.TaxBreakdown.Count > 0) ||
        (AllowFareEditing && ShowServiceCharges);

    // True when the Fare Summary has anything at all to print.
    public bool HasFareContent(BookingModel booking) =>
        HasFareLinesAboveTotal(booking) || ShowSellingFare;

    // Computed, never modifies the original booking.Fare.TotalFare -
    // per the explicit requirement to keep the real Travelport fare
    // untouched. Original Fare + Markup = Selling Fare.
    public decimal CalculateMarkupAmount(decimal originalFare) =>
        AllowFareEditing
            ? (MarkupType == MarkupType.Percentage
                ? originalFare * (MarkupValue / 100m)
                : MarkupValue)
            : 0m;
}

public static class ItineraryPdfGenerator
{
    public static byte[] Generate(
        BookingModel booking,
        AgencySettingsModel agency,
        ItineraryPdfOptions options,
        Dictionary<string, string>? airlineLogoPaths = null)
    {
        airlineLogoPaths ??= new Dictionary<string, string>();

        // IsConnection/LayoverDuration/IsStopover are never set by the
        // normal mapping chain (BookingMapper etc.) - they only get
        // computed here, the same way the live UI computes them before
        // rendering (see BookingWorkspaceView.LoadBooking). Without this
        // call every segment's IsConnection stays false regardless of
        // the actual PNR data.
        new JourneyEngine().BuildJourneys(booking);

        QuestPDF.Settings.License = LicenseType.Community;

        var document = QuestPDF.Fluent.Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                // Deliberately NOT using page.Header() here - that's
                // QuestPDF's mechanism for a RUNNING header that repeats
                // on every page, which caused the agency logo/name banner
                // to reappear on page 2, 3, etc. Word's ComposeHeader is
                // just a normal paragraph/table at the top of the
                // document body, so it only ever appears once - moving
                // this into page.Content() as the first item matches
                // that same "once, on page 1 only" behavior.
                page.Content().Column(column =>
                {
                    column.Item().Element(c => ComposeHeader(c, agency, booking));

                    column.Item().PaddingTop(15).Column(innerColumn =>
                    {
                        innerColumn.Spacing(15);

                        innerColumn.Item().Element(c => ComposePassengers(c, booking));
                        innerColumn.Item().Element(c => ComposeFlights(c, booking, airlineLogoPaths));
                        innerColumn.Item().Element(c => ComposeTickets(c, booking));

                        if (options.ShowFare && options.HasFareContent(booking))
                        {
                            innerColumn.Item().Element(c => ComposeFare(c, booking, options));
                        }
                    });
                });

                page.Footer().AlignCenter().Text(
                    "This itinerary is not a boarding pass. Generated via TravelTech Itinerary 5.")
                    .FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });

        return document.GeneratePdf();
    }

    // ============================================================
    // 1. Top: Logo and Agency Details
    // ============================================================
    private static void ComposeHeader(
        IContainer container, AgencySettingsModel agency, BookingModel booking)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                bool hasLogo =
                    !string.IsNullOrWhiteSpace(agency.LogoFilePath) &&
                    File.Exists(agency.LogoFilePath);

                // Logo alignment: Left/Center/Right, per the requested
                // Settings option. Agency text block sits to the right
                // of the logo when left/center-aligned, or fills the
                // whole row (no logo shown) - QuestPDF rows don't have a
                // clean "float right" primitive, so Right alignment is
                // handled by simply flipping which side the logo column
                // sits on.
                if (hasLogo && agency.LogoAlignment == LogoAlignment.Right)
                {
                    row.RelativeItem().Column(c =>
                        ComposeAgencyText(c, agency, false));

                    // AlignRight so a logo narrower than the 250pt box (e.g.
                    // the default logo) sits at the right edge of the page
                    // instead of floating at the left of its box.
                    row.ConstantItem(250).Height(80).AlignRight()
                        .Image(agency.LogoFilePath).FitArea();
                }
                else if (hasLogo)
                {
                    row.ConstantItem(250).Height(80).AlignLeft()
                        .Image(agency.LogoFilePath).FitArea();

                    row.RelativeItem().PaddingLeft(10)
                        .Column(c => ComposeAgencyText(c, agency, true));
                }
                else
                {
                    row.RelativeItem().Column(c =>
                        ComposeAgencyText(c, agency, false));
                }
            });

            column.Item().PaddingTop(0).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
        });
    }


    private static void ComposeAgencyText(
        ColumnDescriptor column,
        AgencySettingsModel agency,
        bool alignRight)
    {
        if (!string.IsNullOrWhiteSpace(agency.AgencyName))
        {
            var item = column.Item();

            if (alignRight)
                item = item.AlignRight();

            item.Text(agency.AgencyName)
                .FontSize(16).Bold();
        }

        if (!string.IsNullOrWhiteSpace(agency.Address))
        {
            var item = column.Item();

            if (alignRight)
                item = item.AlignRight();

            item.Text(agency.Address)
                .FontSize(9).FontColor(Colors.Grey.Darken1);
        }

        var contactParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(agency.Phone))
            contactParts.Add(agency.Phone);

        if (!string.IsNullOrWhiteSpace(agency.Email))
            contactParts.Add(agency.Email);

        if (contactParts.Count > 0)
        {
            var item = column.Item();

            if (alignRight)
                item = item.AlignRight();

            item.Text(string.Join("  |  ", contactParts))
                .FontSize(9).FontColor(Colors.Grey.Darken1);
        }
    }

    // ============================================================
    // 2. Passenger details with PNR Details and Status
    // ============================================================
    private static void ComposePassengers(IContainer container, BookingModel booking)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text($"PNR: {booking.PNR}").FontSize(14).Bold();

                row.ConstantItem(120).AlignRight().Background(Colors.Grey.Lighten3)
                    .Padding(6).AlignCenter()
                    .Text(BookingStatusHelper.GetStatus(booking)).Bold();
            });

            column.Item().Text(
                $"Created: {booking.CreatedDate:dd MMM yyyy}")
                .FontSize(10).FontColor(Colors.Grey.Darken1);

            column.Item().PaddingTop(8).Element(c => SectionTitle(c, "Passengers"));

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Name");
                    header.Cell().Element(HeaderCell).Text("Type");
                    header.Cell().Element(HeaderCell).Text("Ticket Number");
                    header.Cell().Element(HeaderCell).Text("Frequent Flyer");
                });

                foreach (var passenger in booking.Passengers)
                {
                    table.Cell().Element(BodyCell).Text(passenger.FullName);
                    table.Cell().Element(BodyCell).Text(passenger.PassengerType);
                    table.Cell().Element(BodyCell).Text(passenger.TicketNumber);
                    table.Cell().Element(BodyCell).Text(passenger.FrequentFlyerNumber);
                }
            });
        });
    }

    // ============================================================
    // 3. Flight details
    // ============================================================
    private static void ComposeFlights(
        IContainer container,
        BookingModel booking,
        Dictionary<string, string> airlineLogoPaths)
    {
        container.Column(column =>
        {
            column.Item().Element(c => SectionTitle(c, "Flight Itinerary"));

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
                    column.Item().PaddingTop(6).Text("Outbound")
                        .FontSize(11).Bold().FontColor(Colors.Blue.Darken1);
                    shownOutboundHeading = true;
                }
                else if (inReturnJourney && !shownReturnHeading)
                {
                    column.Item().PaddingTop(10).Text("Return")
                        .FontSize(11).Bold().FontColor(Colors.Blue.Darken1);
                    shownReturnHeading = true;
                }

                if (segment.IsConnection)
                {
                    var layoverPlace = string.IsNullOrWhiteSpace(segment.FromCity)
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

                    column.Item().PaddingTop(6).Background(Colors.Amber.Lighten4)
                        .Padding(4).AlignCenter()
                        .Text($"{connectionType} in {layoverPlace}: {durationText}")
                        .FontSize(8);
                }

                column.Item().PaddingTop(6).ShowEntire().Border(1).BorderColor(Colors.Grey.Lighten2)
                    .Padding(10).Column(seg =>
                    {
                        seg.Item().Height(30).Row(row =>
                        {
                            var airlineCode = segment.MarketingAirline?
                                .Split('-', 2)[0].Trim().ToUpperInvariant() ?? "";

                            var logoPath = airlineLogoPaths.TryGetValue(
                                airlineCode, out var path)
                                ? path
                                : null;

                            if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
                            {
                                row.ConstantItem(28).AlignMiddle().Image(logoPath).FitArea();
                            }

                            row.RelativeItem().AlignMiddle()
                                .PaddingLeft(logoPath != null ? 8 : 0).Text(
                                $"{segment.MarketingAirline} {segment.FlightNumber}").Bold();

                            row.ConstantItem(150).AlignRight().AlignMiddle().Text(
                                segment.DisplayBookingClass);
                        });

                        seg.Item().PaddingTop(6).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Row(codeRow =>
                                {
                                    codeRow.AutoItem().Text(segment.FromAirport).Bold().FontSize(13);
                                    if (!string.IsNullOrWhiteSpace(segment.FromCountry))
                                        codeRow.AutoItem().PaddingLeft(4).AlignBottom()
                                            .Text($"({segment.FromCountry})")
                                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                                });
                                if (!string.IsNullOrWhiteSpace(segment.FromAirportName))
                                    c.Item().Text(segment.FromAirportName)
                                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                                if (!string.IsNullOrWhiteSpace(segment.DepartureTerminal))
                                    c.Item().Text($"Terminal {segment.DepartureTerminal}")
                                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().Text(
                                    $"{segment.DepartureTime:ddd, dd MMM yyyy HH:mm}")
                                    .FontSize(11).Bold();
                            });

                            row.ConstantItem(110).AlignCenter().Column(c =>
                            {
                                c.Item().AlignCenter().Text(segment.DisplayDuration)
                                    .FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().AlignCenter().Text("→").FontSize(14);
                                if (!string.IsNullOrWhiteSpace(segment.Aircraft))
                                    c.Item().AlignCenter().Text(segment.Aircraft)
                                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                            });

                            row.RelativeItem().AlignRight().Column(c =>
                            {
                                c.Item().AlignRight().Row(codeRow =>
                                {
                                    if (!string.IsNullOrWhiteSpace(segment.ToCountry))
                                        codeRow.AutoItem().PaddingRight(4).AlignBottom()
                                            .Text($"({segment.ToCountry})")
                                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                                    codeRow.AutoItem().Text(segment.ToAirport).Bold().FontSize(13);
                                });
                                if (!string.IsNullOrWhiteSpace(segment.ToAirportName))
                                    c.Item().AlignRight().Text(segment.ToAirportName)
                                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                                if (!string.IsNullOrWhiteSpace(segment.ArrivalTerminal))
                                    c.Item().AlignRight().Text($"Terminal {segment.ArrivalTerminal}")
                                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                                c.Item().AlignRight().Text(
                                    $"{segment.ArrivalTime:ddd, dd MMM yyyy HH:mm}")
                                    .FontSize(11).Bold();
                            });
                        });
                    });
            }
        });
    }

    // ============================================================
    // 4. E-ticket Details with Seat / Ancillary / Meal
    // ============================================================
    private static void ComposeTickets(IContainer container, BookingModel booking)
    {
        container.Column(column =>
        {
            column.Item().Element(c => SectionTitle(c, "E-Ticket Details"));

            var mealCodes = new[] { "VGML", "AVML", "BLML", "CHML", "DBML", "FPML", "GFML",
                "HNML", "JNML", "KSML", "LCML", "LFML", "LSML", "MOML", "NLML", "RVML",
                "SFML", "VJML", "VLML", "VOML", "BBML", "PRML" };

            var wheelchairCodes = new[] { "WCHR", "WCHS", "WCHC", "WCBD", "WCBW", "WCMP" };

            // One row per ticket number, not per coupon - a ticket with
            // multiple flight segments (coupons) previously showed as
            // multiple near-duplicate rows with the same ticket number
            // and passenger repeated. Seat/Baggage are combined across
            // that ticket's coupons rather than only showing the first
            // one, so nothing is silently dropped for multi-segment
            // tickets. Meal/Wheelchair are matched per passenger (same
            // surname-matching approach used elsewhere), since
            // booking.Services isn't itself linked to a ticket number.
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

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3); // Ticket Number
                    columns.RelativeColumn(4.5f); // Passenger
                    columns.RelativeColumn(1.2f); // Seat
                    columns.RelativeColumn(1.5f); // Meal
                    columns.RelativeColumn(1.5f); // Wheelchair
                    columns.RelativeColumn(1.2f); // Baggage
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Ticket Number");
                    header.Cell().Element(HeaderCell).Text("Passenger");
                    header.Cell().Element(HeaderCell).Text("Seat");
                    header.Cell().Element(HeaderCell).Text("Meal");
                    header.Cell().Element(HeaderCell).Text("Wheelchair");
                    header.Cell().Element(HeaderCell).Text("Baggage");
                });

                foreach (var ticket in groupedTickets)
                {
                    table.Cell().Element(BodyCell).Text(ticket.TicketNumber);
                    table.Cell().Element(BodyCell).Text(ticket.PassengerName);
                    table.Cell().Element(BodyCell).Text(ticket.Seats);
                    table.Cell().Element(BodyCell).Text(ticket.Meal);
                    table.Cell().Element(BodyCell).Text(ticket.Wheelchair);
                    table.Cell().Element(BodyCell).Text(ticket.Baggage);
                }
            });

            // Ancillary (EMDs)
            if (booking.Emds.Count > 0)
            {
                column.Item().PaddingTop(8).Element(c => SectionTitle(c, "Ancillary Services"));

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(4);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCell).Text("EMD");
                        header.Cell().Element(HeaderCell).Text("Type");
                        header.Cell().Element(HeaderCell).Text("Passenger");
                        header.Cell().Element(HeaderCell).Text("Description");
                        header.Cell().Element(HeaderCell).Text("Status");
                    });

                    foreach (var emd in booking.Emds)
                    {
                        table.Cell().Element(BodyCell).Text(emd.EmdNumber);
                        table.Cell().Element(BodyCell).Text(emd.Type);
                        table.Cell().Element(BodyCell).Text(ResolveDisplayName(emd.PassengerName, booking));
                        table.Cell().Element(BodyCell).Text(emd.Description);
                        table.Cell().Element(BodyCell).Text(emd.Status);
                    }
                });
            }
        });
    }

    // ============================================================
    // 5. Fare Details (if checked)
    // ============================================================
    private static void ComposeFare(
        IContainer container, BookingModel booking, ItineraryPdfOptions options)
    {
        container.Column(column =>
        {
            column.Item().Element(c => SectionTitle(c, "Fare Summary"));

            var markupAmount = options.CalculateMarkupAmount(booking.Fare.TotalFare);
            var finalTotal = booking.Fare.TotalFare + markupAmount;

            column.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10)
                .Column(c =>
                {
                    // Original PNR fare - never modified, always shown
                    // exactly as Travelport returned it.
                    if (options.ShowBaseFare)
                        FareRow(c, "Base Fare", booking.Fare.BaseFare, booking.Fare.Currency);

                    if (options.ShowTaxes)
                        FareRow(c, "Taxes", booking.Fare.Taxes, booking.Fare.Currency);

                    // Individual tax code breakdown (e.g. YQ 6.800, YR 8.800) - shown
                    // indented/smaller underneath the Taxes total, not replacing it,
                    // since the total is still needed for the running Base+Taxes+Markup
                    // sum below.
                    foreach (var tax in booking.Fare.TaxBreakdown.Where(_ => options.ShowTaxBreakdown))
                    {
                        c.Item().PaddingLeft(10).Row(row =>
                        {
                            row.RelativeItem().Text(tax.Code).FontSize(8).FontColor(Colors.Grey.Darken1);
                            row.ConstantItem(120).AlignRight()
                                .Text($"{booking.Fare.Currency} {tax.Amount:N2}")
                                .FontSize(8).FontColor(Colors.Grey.Darken1);
                        });
                    }

                    // Markup shown as a line item in the same running
                    // addition as Base Fare/Taxes, not as a separate
                    // block after an already-finalized Total - so the
                    // breakdown reads as Base + Taxes + Markup = Selling
                    // Fare, all in one sum.
                    if (options.AllowFareEditing && options.ShowServiceCharges)
                    {
                        var markupLabel = options.MarkupType == MarkupType.Percentage
                            ? $"Service Charges ({options.MarkupValue:0.##}%)"
                            : "Service Charges";

                        FareRow(c, markupLabel, markupAmount, booking.Fare.Currency);
                    }

                    if (options.ShowSellingFare)
                    {
                        if (options.HasFareLinesAboveTotal(booking))
                            c.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                        c.Item().PaddingTop(6).Row(row =>
                        {
                            var totalLabel = options.AllowFareEditing ? "Selling Fare" : "Total Fare";
                            var totalColor = options.AllowFareEditing ? Colors.Blue.Darken2 : Colors.Black;

                            row.RelativeItem().Text(totalLabel).Bold().FontSize(12).FontColor(totalColor);
                            row.ConstantItem(120).AlignRight()
                                .Text($"{booking.Fare.Currency} {finalTotal:N2}")
                                .Bold().FontSize(12).FontColor(totalColor);
                        });
                    }
                });
        });
    }

    private static void FareRow(ColumnDescriptor column, string label, decimal value, string currency)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label);
            row.ConstantItem(120).AlignRight().Text($"{currency} {value:N2}");
        });
    }

    // ============================================================
    // Shared helpers
    // ============================================================
    // Ticket/EMD records carry PassengerName as a raw SDK-format string
    // (SURNAME/FIRSTNAME PREFIX, e.g. "DIDER/ASHRAFUL ISLAM MR") - that
    // format is needed elsewhere in the app for matching purposes, but
    // for display we want the same Title-First-Last order the Passengers
    // table already shows. Match on surname (same approach used for seat
    // matching earlier in this project) rather than the full formatted
    // string, since exact formatting can vary slightly between sources.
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

    private static void SectionTitle(IContainer container, string title)
    {
        container.Text(title).FontSize(13).Bold().FontColor(Colors.Blue.Darken2);
    }

    private static IContainer HeaderCell(IContainer container) =>
        container.Background(Colors.Grey.Lighten3).Padding(5).DefaultTextStyle(x => x.FontSize(8).Bold());

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).DefaultTextStyle(x => x.FontSize(9));
}