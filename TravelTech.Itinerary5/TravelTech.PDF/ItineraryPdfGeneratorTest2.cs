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

// Colorful/Branded layout - bold solid-color header block, larger
// typography for passenger/flight sections. Placeholder design, meant
// to be refined later.
public static class ItineraryPdfGeneratorTest2
{
    private static readonly string BrandColor = Colors.Blue.Darken2;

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
                page.Margin(0);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                page.Content().Column(column =>
                {
                    column.Item().Element(c => ComposeHeader(c, agency, booking));

                    column.Item().Padding(30).Column(inner =>
                    {
                        inner.Spacing(18);

                        inner.Item().Element(c => ComposePassengers(c, booking));
                        inner.Item().Element(c => ComposeFlights(c, booking, airlineLogoPaths));
                        inner.Item().Element(c => ComposeTickets(c, booking));

                        if (options.ShowFare)
                        {
                            inner.Item().Element(c => ComposeFare(c, booking, options));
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

    private static void ComposeHeader(IContainer container, AgencySettingsModel agency, BookingModel booking)
    {
        container.Background(BrandColor).Padding(30).Row(row =>
        {
            row.RelativeItem().Column(c =>
            {
                if (!string.IsNullOrWhiteSpace(agency.AgencyName))
                    c.Item().Text(agency.AgencyName).FontSize(22).Bold().FontColor(Colors.White);

                if (!string.IsNullOrWhiteSpace(agency.Address))
                    c.Item().Text(agency.Address).FontSize(9).FontColor(Colors.Blue.Lighten4);
            });

            row.ConstantItem(160).AlignRight().Column(c =>
            {
                c.Item().AlignRight().Text("ITINERARY").FontSize(9).FontColor(Colors.Blue.Lighten4);
                c.Item().AlignRight().Text(booking.PNR).FontSize(20).Bold().FontColor(Colors.White);
                c.Item().AlignRight().Background(Colors.White).Padding(4)
                    .Text(BookingStatusHelper.GetStatus(booking)).FontSize(9).Bold().FontColor(BrandColor);
            });
        });
    }

    private static void ComposePassengers(IContainer container, BookingModel booking)
    {
        container.Column(c =>
        {
            c.Item().Text("Passengers").FontSize(14).Bold().FontColor(BrandColor);

            c.Item().PaddingTop(6).Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(3);
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                });

                table.Header(h =>
                {
                    h.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Name").Bold();
                    h.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Type").Bold();
                    h.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Ticket").Bold();
                });

                foreach (var p in booking.Passengers)
                {
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(p.FullName);
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(p.PassengerType);
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(p.TicketNumber);
                }
            });
        });
    }

    private static void ComposeFlights(
        IContainer container, BookingModel booking, Dictionary<string, string> airlineLogoPaths)
    {
        container.Column(c =>
        {
            c.Item().Text("Flight Itinerary").FontSize(14).Bold().FontColor(BrandColor);

            bool shownReturn = false;

            foreach (var segment in booking.Segments)
            {
                if (segment.IsReturnSegment && !shownReturn)
                {
                    c.Item().PaddingTop(8).Text("RETURN").FontSize(10).Bold().FontColor(Colors.Orange.Darken2);
                    shownReturn = true;
                }

                c.Item().PaddingTop(8).Background(Colors.Grey.Lighten4).Padding(12).Column(seg =>
                {
                    seg.Item().Text($"{segment.MarketingAirline} {segment.FlightNumber}")
                        .FontSize(11).Bold().FontColor(BrandColor);

                    seg.Item().PaddingTop(4).Row(r =>
                    {
                        r.RelativeItem().Text($"{segment.FromAirport} {segment.DepartureTime:HH:mm}").FontSize(13).Bold();
                        r.ConstantItem(30).AlignCenter().Text("→").FontSize(14).FontColor(BrandColor);
                        r.RelativeItem().AlignRight().Text($"{segment.ArrivalTime:HH:mm} {segment.ToAirport}").FontSize(13).Bold();
                    });

                    seg.Item().Text($"{segment.DepartureTime:ddd, dd MMM yyyy}  •  {segment.DisplayDuration}  •  {segment.DisplayBookingClass}")
                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                });

                if (segment.IsConnection)
                {
                    c.Item().PaddingTop(4).Background(Colors.Orange.Lighten4).Padding(6).AlignCenter()
                        .Text($"Layover: {segment.LayoverDuration.Hours}h {segment.LayoverDuration.Minutes}m")
                        .FontSize(8);
                }
            }
        });
    }

    private static void ComposeTickets(IContainer container, BookingModel booking)
    {
        container.Column(c =>
        {
            c.Item().Text("E-Ticket Details").FontSize(14).Bold().FontColor(BrandColor);

            var grouped = booking.Tickets.GroupBy(t => t.TicketNumber).ToList();

            c.Item().PaddingTop(6).Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(3);
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(2);
                });

                table.Header(h =>
                {
                    h.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Ticket").Bold();
                    h.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Seat").Bold();
                    h.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Baggage").Bold();
                });

                foreach (var g in grouped)
                {
                    var seats = string.Join(", ", g.Select(t => t.SeatNumber).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
                    var baggage = string.Join(", ", g.Select(t => t.DisplayBaggage).Where(b => !string.IsNullOrWhiteSpace(b)).Distinct());

                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(g.Key);
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(seats);
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(baggage);
                }
            });
        });
    }

    private static void ComposeFare(IContainer container, BookingModel booking, ItineraryPdfOptions options)
    {
        var markup = options.CalculateMarkupAmount(booking.Fare.TotalFare);
        var total = booking.Fare.TotalFare + markup;
        var label = options.AllowFareEditing ? "Selling Fare" : "Total Fare";

        container.Background(BrandColor).Padding(15).Row(row =>
        {
            row.RelativeItem().Column(c =>
            {
                c.Item().Text("Base Fare").FontSize(8).FontColor(Colors.Blue.Lighten4);
                c.Item().Text($"{booking.Fare.Currency} {booking.Fare.BaseFare:N2}").FontColor(Colors.White);
            });
            row.RelativeItem().Column(c =>
            {
                c.Item().Text("Taxes").FontSize(8).FontColor(Colors.Blue.Lighten4);
                c.Item().Text($"{booking.Fare.Currency} {booking.Fare.Taxes:N2}").FontColor(Colors.White);
            });
            row.RelativeItem().Column(c =>
            {
                c.Item().Text(label).FontSize(8).FontColor(Colors.Blue.Lighten4);
                c.Item().Text($"{booking.Fare.Currency} {total:N2}").FontSize(14).Bold().FontColor(Colors.White);
            });
        });
    }
}