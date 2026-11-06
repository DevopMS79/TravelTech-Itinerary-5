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

// Table-heavy/Dense layout - everything in structured grid tables,
// maximizing information density with minimal whitespace. Placeholder
// design, meant to be refined later.
public static class ItineraryPdfGeneratorTest3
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
                page.Margin(20);
                page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Arial"));

                page.Content().Column(column =>
                {
                    column.Item().Element(c => ComposeHeader(c, agency, booking));

                    column.Item().PaddingTop(8).Column(inner =>
                    {
                        inner.Spacing(10);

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

    private static IContainer HeaderCell(IContainer container) =>
        container.Background(Colors.Grey.Darken1).Padding(4)
            .DefaultTextStyle(x => x.FontSize(7).Bold().FontColor(Colors.White));

    private static IContainer BodyCell(IContainer container) =>
        container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(4)
            .DefaultTextStyle(x => x.FontSize(8));

    private static void ComposeHeader(IContainer container, AgencySettingsModel agency, BookingModel booking)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(2);
                cols.RelativeColumn(1);
                cols.RelativeColumn(1);
            });

            table.Cell().Padding(4).Text(agency.AgencyName ?? "").FontSize(12).Bold();
            table.Cell().Padding(4).AlignCenter().Text($"PNR: {booking.PNR}").FontSize(11).Bold();
            table.Cell().Padding(4).AlignRight().Text(BookingStatusHelper.GetStatus(booking))
                .FontSize(10).Bold().FontColor(Colors.Blue.Darken2);
        });
    }

    private static void ComposePassengers(IContainer container, BookingModel booking)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(3);
                cols.RelativeColumn(1);
                cols.RelativeColumn(2);
            });

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("PASSENGER");
                h.Cell().Element(HeaderCell).Text("TYPE");
                h.Cell().Element(HeaderCell).Text("TICKET NUMBER");
            });

            foreach (var p in booking.Passengers)
            {
                table.Cell().Element(BodyCell).Text(p.FullName);
                table.Cell().Element(BodyCell).Text(p.PassengerType);
                table.Cell().Element(BodyCell).Text(p.TicketNumber);
            }
        });
    }

    private static void ComposeFlights(IContainer container, BookingModel booking)
    {
        container.Column(column =>
        {
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(1);
                });

                table.Header(h =>
                {
                    h.Cell().Element(HeaderCell).Text("FLIGHT");
                    h.Cell().Element(HeaderCell).Text("FROM");
                    h.Cell().Element(HeaderCell).Text("TO");
                    h.Cell().Element(HeaderCell).Text("DEPART");
                    h.Cell().Element(HeaderCell).Text("ARRIVE");
                    h.Cell().Element(HeaderCell).Text("CLASS");
                });

                foreach (var segment in booking.Segments)
                {
                    table.Cell().Element(BodyCell).Text($"{segment.MarketingAirline} {segment.FlightNumber}");
                    table.Cell().Element(BodyCell).Text(segment.FromAirport);
                    table.Cell().Element(BodyCell).Text(segment.ToAirport);
                    table.Cell().Element(BodyCell).Text($"{segment.DepartureTime:ddd dd MMM HH:mm}");
                    table.Cell().Element(BodyCell).Text($"{segment.ArrivalTime:HH:mm}");
                    table.Cell().Element(BodyCell).Text(segment.DisplayBookingClass);
                }
            });

            foreach (var segment in booking.Segments.Where(s => s.IsConnection))
            {
                column.Item().PaddingTop(2).Background(Colors.Amber.Lighten4).Padding(3)
                    .Text($"Layover before {segment.FromAirport}: {segment.LayoverDuration.Hours}h {segment.LayoverDuration.Minutes}m")
                    .FontSize(7);
            }
        });
    }

    private static void ComposeTickets(IContainer container, BookingModel booking)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(3);
                cols.RelativeColumn(3);
                cols.RelativeColumn(1);
                cols.RelativeColumn(2);
            });

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("TICKET NUMBER");
                h.Cell().Element(HeaderCell).Text("PASSENGER");
                h.Cell().Element(HeaderCell).Text("SEAT");
                h.Cell().Element(HeaderCell).Text("BAGGAGE");
            });

            var grouped = booking.Tickets.GroupBy(t => t.TicketNumber);

            foreach (var g in grouped)
            {
                var seats = string.Join(", ", g.Select(t => t.SeatNumber).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
                var baggage = string.Join(", ", g.Select(t => t.DisplayBaggage).Where(b => !string.IsNullOrWhiteSpace(b)).Distinct());
                var passengerName = g.First().PassengerName;

                table.Cell().Element(BodyCell).Text(g.Key);
                table.Cell().Element(BodyCell).Text(passengerName);
                table.Cell().Element(BodyCell).Text(seats);
                table.Cell().Element(BodyCell).Text(baggage);
            }
        });
    }

    private static void ComposeFare(IContainer container, BookingModel booking, ItineraryPdfOptions options)
    {
        var markup = options.CalculateMarkupAmount(booking.Fare.TotalFare);
        var total = booking.Fare.TotalFare + markup;
        var label = options.AllowFareEditing ? "SELLING FARE" : "TOTAL FARE";

        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(1);
                cols.RelativeColumn(1);
                cols.RelativeColumn(1);
            });

            table.Header(h =>
            {
                h.Cell().Element(HeaderCell).Text("BASE FARE");
                h.Cell().Element(HeaderCell).Text("TAXES");
                h.Cell().Element(HeaderCell).Text(label);
            });

            table.Cell().Element(BodyCell).Text($"{booking.Fare.Currency} {booking.Fare.BaseFare:N2}");
            table.Cell().Element(BodyCell).Text($"{booking.Fare.Currency} {booking.Fare.Taxes:N2}");
            table.Cell().Element(BodyCell).Text($"{booking.Fare.Currency} {total:N2}").Bold();
        });
    }
}