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

                page.Header().Element(c => ComposeHeader(c, agency, booking));

                page.Content().PaddingTop(15).Column(column =>
                {
                    column.Spacing(15);

                    column.Item().Element(c => ComposePassengers(c, booking));
                    column.Item().Element(c => ComposeFlights(c, booking, airlineLogoPaths));
                    column.Item().Element(c => ComposeTickets(c, booking));

                    if (options.ShowFare)
                    {
                        column.Item().Element(c => ComposeFare(c, booking));
                    }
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
                    row.RelativeItem().Column(c => ComposeAgencyText(c, agency));
                    row.ConstantItem(100).Height(50)
                        .Image(agency.LogoFilePath).FitArea();
                }
                else if (hasLogo)
                {
                    row.ConstantItem(100).Height(50)
                        .Image(agency.LogoFilePath).FitArea();
                    row.RelativeItem().PaddingLeft(10)
                        .Column(c => ComposeAgencyText(c, agency));
                }
                else
                {
                    row.RelativeItem().Column(c => ComposeAgencyText(c, agency));
                }
            });

            column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
        });
    }

    private static void ComposeAgencyText(ColumnDescriptor column, AgencySettingsModel agency)
    {
        if (!string.IsNullOrWhiteSpace(agency.AgencyName))
        {
            column.Item().Text(agency.AgencyName).FontSize(16).Bold();
        }

        if (!string.IsNullOrWhiteSpace(agency.Address))
        {
            column.Item().Text(agency.Address).FontSize(9).FontColor(Colors.Grey.Darken1);
        }

        var contactParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(agency.Phone))
            contactParts.Add(agency.Phone);

        if (!string.IsNullOrWhiteSpace(agency.Email))
            contactParts.Add(agency.Email);

        if (contactParts.Count > 0)
        {
            column.Item().Text(string.Join("  |  ", contactParts))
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
                row.RelativeItem().Text($"PNR: {booking.PNR}").FontSize(18).Bold();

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

                column.Item().PaddingTop(6).Border(1).BorderColor(Colors.Grey.Lighten2)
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
                                c.Item().Text(
                                    $"{segment.DepartureTime:dd MMM yyyy HH:mm}")
                                    .FontSize(9);
                                if (!string.IsNullOrWhiteSpace(segment.DepartureTerminal))
                                    c.Item().Text($"Terminal {segment.DepartureTerminal}")
                                        .FontSize(8).FontColor(Colors.Grey.Darken1);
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
                                c.Item().AlignRight().Text(
                                    $"{segment.ArrivalTime:dd MMM yyyy HH:mm}")
                                    .FontSize(9);
                                if (!string.IsNullOrWhiteSpace(segment.ArrivalTerminal))
                                    c.Item().AlignRight().Text($"Terminal {segment.ArrivalTerminal}")
                                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                        });

                        if (segment.IsConnection)
                        {
                            var layoverPlace = string.IsNullOrWhiteSpace(segment.ToCity)
                                ? segment.ToAirport
                                : $"{segment.ToCity} ({segment.ToAirport})";

                            seg.Item().PaddingTop(6).Background(Colors.Amber.Lighten4)
                                .Padding(4).AlignCenter()
                                .Text($"Layover in {layoverPlace}: {segment.LayoverDuration.Hours}h {segment.LayoverDuration.Minutes}m")
                                .FontSize(8);
                        }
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

            // One row per ticket number, not per coupon - a ticket with
            // multiple flight segments (coupons) previously showed as
            // multiple near-duplicate rows with the same ticket number
            // and passenger repeated. Seat/Baggage are combined across
            // that ticket's coupons rather than only showing the first
            // one, so nothing is silently dropped for multi-segment
            // tickets.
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

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Ticket Number");
                    header.Cell().Element(HeaderCell).Text("Passenger");
                    header.Cell().Element(HeaderCell).Text("Seat");
                    header.Cell().Element(HeaderCell).Text("Baggage");
                });

                foreach (var ticket in groupedTickets)
                {
                    table.Cell().Element(BodyCell).Text(ticket.TicketNumber);
                    table.Cell().Element(BodyCell).Text(ticket.PassengerName);
                    table.Cell().Element(BodyCell).Text(ticket.Seats);
                    table.Cell().Element(BodyCell).Text(ticket.Baggage);
                }
            });

            // Meal, per passenger (segment-level meal code)
            var meals = booking.Segments
                .Where(s => !string.IsNullOrWhiteSpace(s.MealCode))
                .Select(s => $"{s.DisplayFlight}: {s.MealCode}")
                .Distinct()
                .ToList();

            if (meals.Count > 0)
            {
                column.Item().PaddingTop(8).Text("Meals").Bold().FontSize(9);
                column.Item().Text(string.Join("  •  ", meals)).FontSize(9);
            }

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
    private static void ComposeFare(IContainer container, BookingModel booking)
    {
        container.Column(column =>
        {
            column.Item().Element(c => SectionTitle(c, "Fare Summary"));

            column.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10)
                .Column(c =>
                {
                    FareRow(c, "Base Fare", booking.Fare.BaseFare, booking.Fare.Currency);
                    FareRow(c, "Taxes", booking.Fare.Taxes, booking.Fare.Currency);
                    FareRow(c, "Service Charge", booking.Fare.ServiceCharge, booking.Fare.Currency);

                    c.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    c.Item().PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Text("Total Fare").Bold();
                        row.ConstantItem(120).AlignRight()
                            .Text(booking.Fare.DisplayTotal).Bold().FontSize(12);
                    });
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