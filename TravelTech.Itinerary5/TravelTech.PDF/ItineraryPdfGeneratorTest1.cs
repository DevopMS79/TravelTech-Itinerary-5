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

// Compact/Minimal layout - single column, small fonts, no bordered
// cards. Meant as a quick at-a-glance summary rather than a detailed
// document. Placeholder design, meant to be refined later.
public static class ItineraryPdfGeneratorTest1
{
    public static byte[] Generate(
        BookingModel booking,
        AgencySettingsModel agency,
        ItineraryPdfOptions options,
        Dictionary<string, string>? airlineLogoPaths = null)
    {
        airlineLogoPaths ??= new Dictionary<string, string>();

        new JourneyEngine().BuildJourneys(booking);

        QuestPDF.Settings.License = LicenseType.Community;

        var document = QuestPDF.Fluent.Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(25);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Arial"));

                page.Content().Column(column =>
                {
                    column.Item().Element(c => ComposeHeader(c, agency, booking));

                    column.Item().PaddingTop(10).Column(inner =>
                    {
                        inner.Spacing(8);

                        inner.Item().Element(c => ComposePassengers(c, booking));
                        inner.Item().Element(c => ComposeFlights(c, booking));
                        inner.Item().Element(c => ComposeTickets(c, booking));

                        if (options.ShowFare)
                        {
                            inner.Item().Element(c => ComposeFare(c, booking, options));
                        }
                    });
                });

                page.Footer().AlignCenter().Text(
                    "This itinerary is not a boarding pass. Generated via TravelTech Itinerary 5.")
                    .FontSize(7).FontColor(Colors.Grey.Medium);
            });
        });

        return document.GeneratePdf();
    }

    private static void ComposeHeader(
        IContainer container,
        AgencySettingsModel agency,
        BookingModel booking)
    {
        container.Column(column =>
        {
            // ============================================================
            // TOP HEADER
            // ============================================================

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    if (!string.IsNullOrWhiteSpace(agency.AgencyName))
                    {
                        left.Item()
                            .Text(agency.AgencyName)
                            .FontSize(13)
                            .Bold();
                    }

                    if (!string.IsNullOrWhiteSpace(agency.Address))
                    {
                        left.Item()
                            .Text(agency.Address)
                            .FontSize(7)
                            .FontColor(Colors.Grey.Darken1);
                    }
                });

                row.ConstantItem(150).AlignRight().Column(right =>
                {
                    right.Item()
                        .AlignRight()
                        .Text("ITINERARY")
                        .FontSize(7)
                        .FontColor(Colors.Grey.Darken1);

                    right.Item()
                        .AlignRight()
                        .Text(booking.PNR)
                        .FontSize(12)
                        .Bold();
                });
            });

            // ============================================================
            // CONTACT / ISSUE BAR
            // ============================================================

            column.Item()
                .PaddingTop(5)
                .Background(Colors.Grey.Lighten4)
                .PaddingVertical(4)
                .PaddingHorizontal(8)
                .Row(row =>
                {
                    row.RelativeItem().Text(text =>
                    {
                        text.Span("Issued: ")
                            .FontSize(7);

                        text.Span(
                                $"{booking.CreatedDate:dd MMM yyyy}")
                            .FontSize(7)
                            .Bold();
                    });

                    row.RelativeItem().Text(text =>
                    {
                        text.Span("Phone: ")
                            .FontSize(7);

                        text.Span(agency.Phone ?? "")
                            .FontSize(7)
                            .Bold();
                    });

                    row.RelativeItem().Text(text =>
                    {
                        text.Span("Email: ")
                            .FontSize(7);

                        text.Span(agency.Email ?? "")
                            .FontSize(7)
                            .Bold();
                    });
                });

            // ============================================================
            // HEADER SEPARATOR
            // ============================================================

            column.Item()
                .PaddingTop(3)
                .LineHorizontal(1)
                .LineColor(Colors.Blue.Darken4);
        });
    }


    private static void ComposePassengers(
    IContainer container,
    BookingModel booking)
    {
        container.Column(column =>
        {
            foreach (var passenger in booking.Passengers)
            {
                column.Item()
                    .PaddingVertical(2)
                    .Row(row =>
                    {
                        row.RelativeItem().Text(text =>
                        {
                            text.Span(passenger.FullName)
                                .Bold()
                                .FontSize(9);

                            text.Span($"    {passenger.PassengerType}")
                                .FontSize(8);
                        });

                        row.ConstantItem(180)
                            .AlignRight()
                            .Text(text =>
                            {
                                text.Span("E-Ticket ")
                                    .FontSize(7)
                                    .FontColor(Colors.Grey.Darken1);

                                text.Span(passenger.TicketNumber)
                                    .FontSize(8);
                            });
                    });
            }
        });
    }

    private static void ComposeFlights(
    IContainer container,
    BookingModel booking)
    {
        container.Column(column =>
        {
            DateTime? currentDate = null;
            bool shownReturn = false;

            foreach (var segment in booking.Segments)
            {
                // ========================================================
                // Return marker
                // ========================================================

                if (segment.IsReturnSegment && !shownReturn)
                {
                    shownReturn = true;
                }                


                // ========================================================
                // Layover / Stopover
                // ========================================================

                if (segment.IsConnection)
                {
                    var connectionPlace =
                        string.IsNullOrWhiteSpace(segment.FromCity)
                            ? segment.FromAirport
                            : $"{segment.FromCity} ({segment.FromAirport})";

                    var durationText = segment.IsStopover
                        ? $"{segment.LayoverDuration.Days}d " +
                          $"{segment.LayoverDuration.Hours}h " +
                          $"{segment.LayoverDuration.Minutes}m"
                        : $"{(int)segment.LayoverDuration.TotalHours}h " +
                          $"{segment.LayoverDuration.Minutes}m";

                    var connectionType =
                        segment.IsStopover
                            ? "Stopover"
                            : "Layover";

                    column.Item()
                        .PaddingVertical(2)
                        .AlignCenter()
                        .Text($"{connectionType} in {connectionPlace}: {durationText}")
                        .FontSize(7)
                        .FontColor(Colors.Orange.Darken2);
                }

                // ========================================================
                // Date header
                // ========================================================

                var flightDate = segment.DepartureTime.Date;

                if (currentDate != flightDate)
                {
                    currentDate = flightDate;

                    column.Item()
                        .PaddingTop(4)
                        .Background(Colors.Blue.Darken2)
                        .PaddingVertical(3)
                        .PaddingHorizontal(6)
                        .Text(segment.DepartureTime.ToString("dddd, dd MMMM yyyy").ToUpperInvariant())
                        .FontSize(7)
                        .Bold()
                        .FontColor(Colors.White);
                }

                // ========================================================
                // Flight row
                // ========================================================

                column.Item()
                    .Border(1)
                    .BorderColor(Colors.Grey.Lighten2)
                    .PaddingVertical(3)
                    .PaddingHorizontal(5)
                    .Row(row =>
                    {
                        // ------------------------------------------------
                        // Airline / Flight
                        // ------------------------------------------------

                        row.ConstantItem(105)
                            .Column(left =>
                            {
                                left.Item()
                                    .Text(text =>
                                    {
                                        text.Span(
                                                $"{segment.MarketingAirline} {segment.FlightNumber}")
                                            .Bold()
                                            .FontSize(8);
                                    });

                                left.Item()
                                    .Text(segment.MarketingAirline)
                                    .FontSize(6)
                                    .FontColor(Colors.Grey.Darken1);
                            });

                        // ------------------------------------------------
                        // Route + time
                        // ------------------------------------------------

                        row.RelativeItem()
                            .Column(middle =>
                            {
                                middle.Item().Text(text =>
                                {
                                    text.Span(segment.FromAirport)
                                        .Bold()
                                        .FontSize(8);

                                    text.Span(" → ")
                                        .FontSize(7)
                                        .FontColor(Colors.Grey.Darken1);

                                    text.Span(segment.ToAirport)
                                        .Bold()
                                        .FontSize(8);
                                });

                                middle.Item().Text(text =>
                                {
                                    text.Span(
                                            $"{segment.DepartureTime:HH:mm}")
                                        .FontSize(7);

                                    text.Span(" → ")
                                        .FontSize(6)
                                        .FontColor(Colors.Grey.Darken1);

                                    text.Span(
                                            $"{segment.ArrivalTime:HH:mm}")
                                        .FontSize(7);

                                    text.Span(
                                            $"   {segment.DisplayDuration}")
                                        .FontSize(6)
                                        .FontColor(Colors.Grey.Darken1);
                                });
                            });

                        // ------------------------------------------------
                        // Booking class
                        // ------------------------------------------------

                        row.ConstantItem(70)
                            .AlignMiddle()
                            .AlignCenter()
                            .Background(Colors.Grey.Lighten4)
                            .PaddingVertical(2)
                            .Text(segment.DisplayBookingClass)
                            .FontSize(7)
                            .Bold();
                    });
            }
        });
    }

    private static void ComposeTickets(
    IContainer container,
    BookingModel booking)
    {
        container.Column(column =>
        {
            column.Item()
                .PaddingTop(4)
                .Text("E-TICKET DETAILS")
                .FontSize(8)
                .Bold()
                .FontColor(Colors.Grey.Darken1);

            var mealCodes = new[]
            {
            "VGML", "AVML", "BLML", "CHML", "DBML", "FPML",
            "GFML", "HNML", "JNML", "KSML", "LCML", "LFML",
            "LSML", "MOML", "NLML", "RVML", "SFML", "VJML",
            "VLML", "VOML", "BBML", "PRML"
        };

            var wheelchairCodes = new[]
            {
            "WCHR", "WCHS", "WCHC", "WCBD", "WCBW", "WCMP"
        };

            var groupedTickets = booking.Tickets
                .GroupBy(t => t.TicketNumber)
                .Select(g =>
                {
                    var resolvedName =
                        ResolveDisplayName(
                            g.First().PassengerName,
                            booking);

                    var passengerServices = booking.Services
                        .Where(s =>
                            ResolveDisplayName(
                                s.PassengerName,
                                booking) == resolvedName)
                        .ToList();

                    return new
                    {
                        TicketNumber = g.Key,
                        PassengerName = resolvedName,

                        Seats = string.Join(", ",
                            g.Select(t => t.SeatNumber)
                                .Where(s =>
                                    !string.IsNullOrWhiteSpace(s))
                                .Distinct()),

                        Baggage = string.Join(", ",
                            g.Select(t => t.DisplayBaggage)
                                .Where(b =>
                                    !string.IsNullOrWhiteSpace(b))
                                .Distinct()),

                        Meal = string.Join(", ",
                            passengerServices
                                .Where(s =>
                                    mealCodes.Contains(
                                        s.Code?.ToUpperInvariant()))
                                .Select(s => s.Code)
                                .Distinct()),

                        Wheelchair = string.Join(", ",
                            passengerServices
                                .Where(s =>
                                    wheelchairCodes.Contains(
                                        s.Code?.ToUpperInvariant()))
                                .Select(s => s.Code)
                                .Distinct())
                    };
                })
                .ToList();

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);       // Ticket Number
                    columns.RelativeColumn(4.5f);     // Passenger
                    columns.RelativeColumn(1.2f);     // Seat
                    columns.RelativeColumn(1.5f);     // Meal
                    columns.RelativeColumn(1.5f);     // Wheelchair
                    columns.RelativeColumn(1.2f);     // Baggage
                });

                table.Header(header =>
                {
                    header.Cell()
                        .Element(HeaderCell)
                        .Text("Ticket Number");

                    header.Cell()
                        .Element(HeaderCell)
                        .Text("Passenger");

                    header.Cell()
                        .Element(HeaderCell)
                        .Text("Seat");

                    header.Cell()
                        .Element(HeaderCell)
                        .Text("Meal");

                    header.Cell()
                        .Element(HeaderCell)
                        .Text("Wheelchair");

                    header.Cell()
                        .Element(HeaderCell)
                        .Text("Baggage");
                });

                foreach (var ticket in groupedTickets)
                {
                    table.Cell()
                        .Element(BodyCell)
                        .Text(ticket.TicketNumber);

                    table.Cell()
                        .Element(BodyCell)
                        .Text(ticket.PassengerName);

                    table.Cell()
                        .Element(BodyCell)
                        .Text(ticket.Seats);

                    table.Cell()
                        .Element(BodyCell)
                        .Text(ticket.Meal);

                    table.Cell()
                        .Element(BodyCell)
                        .Text(ticket.Wheelchair);

                    table.Cell()
                        .Element(BodyCell)
                        .Text(ticket.Baggage);
                }
            });
        });
    }

    private static void ComposeFare(
    IContainer container,
    BookingModel booking,
    ItineraryPdfOptions options)
    {
        var markup =
            options.CalculateMarkupAmount(
                booking.Fare.TotalFare);

        var total =
            booking.Fare.TotalFare + markup;

        container.Column(column =>
        {
            column.Item()
                .PaddingTop(6)
                .Text("FARE SUMMARY")
                .FontSize(8)
                .Bold()
                .FontColor(Colors.Grey.Darken1);

            column.Item()
                .PaddingTop(2)
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(6)
                .Column(fare =>
                {
                    FareRow(
                        fare,
                        "Base Fare",
                        booking.Fare.BaseFare,
                        booking.Fare.Currency);

                    FareRow(
                        fare,
                        "Taxes",
                        booking.Fare.Taxes,
                        booking.Fare.Currency);

                    if (options.AllowFareEditing)
                    {
                        var markupLabel =
                            options.MarkupType ==
                            MarkupType.Percentage
                                ? $"Service Charges ({options.MarkupValue:0.##}%)"
                                : "Service Charges";

                        FareRow(
                            fare,
                            markupLabel,
                            markup,
                            booking.Fare.Currency);
                    }

                    fare.Item()
                        .PaddingTop(4)
                        .LineHorizontal(1)
                        .LineColor(Colors.Grey.Lighten2);

                    fare.Item()
                        .PaddingTop(4)
                        .Row(row =>
                        {
                            var label =
                                options.AllowFareEditing
                                    ? "Selling Fare"
                                    : "Total Fare";

                            row.RelativeItem()
                                .Text(label)
                                .Bold()
                                .FontSize(10);

                            row.ConstantItem(120)
                                .AlignRight()
                                .Text(
                                    $"{booking.Fare.Currency} {total:N3}")
                                .Bold()
                                .FontSize(10);
                        });
                });
        });
    }

    private static string ResolveDisplayName(
    string rawPassengerName,
    BookingModel booking)
    {
        if (string.IsNullOrWhiteSpace(rawPassengerName))
            return rawPassengerName;

        var surname =
            rawPassengerName
                .Split('/')
                .FirstOrDefault()
                ?.Trim();

        if (string.IsNullOrWhiteSpace(surname))
            return rawPassengerName;

        var match = booking.Passengers.FirstOrDefault(p =>
            !string.IsNullOrWhiteSpace(p.LastName) &&
            surname.Equals(
                p.LastName,
                StringComparison.OrdinalIgnoreCase));

        return match?.FullName ?? rawPassengerName;
    }

    private static IContainer HeaderCell(IContainer container) =>
    container
        .Background(Colors.Grey.Lighten3)
        .Padding(4)
        .DefaultTextStyle(x =>
            x.FontSize(7).Bold());

    private static IContainer BodyCell(IContainer container) =>
        container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten3)
            .Padding(4)
            .DefaultTextStyle(x =>
                x.FontSize(8));

    private static void FareRow(
    ColumnDescriptor column,
    string label,
    decimal value,
    string currency)
    {
        column.Item()
            .Row(row =>
            {
                row.RelativeItem()
                    .Text(label)
                    .FontSize(8);

                row.ConstantItem(120)
                    .AlignRight()
                    .Text($"{currency} {value:N3}")
                    .FontSize(8);
            });
    }

}