//using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Providers;
//using TravelTech.Core.SampleData;
using TravelTech.Core.Services;
using TravelTech.UI.Controls;
using System.Linq;
using TravelTech.Core.Services.Reference;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views;

public partial class BookingWorkspaceView : UserControl
{
    private readonly IBookingProvider _provider;
    private readonly ReferenceEngine _referenceEngine;

    // Kept so the Preview button (see PreviewButton_Click) has a booking
    // to work with without re-reading the JSON file again.
    private BookingModel? _currentBooking;

    public BookingWorkspaceView()
    {
        InitializeComponent();

        _provider = ProviderFactory.Create();

        _referenceEngine = new ReferenceEngine();

        // Wait for the user to enter a PNR.
    }

    private void LoadBooking(string? pnr = null)
    {
        ApplicationLogger.Information(
            "Booking workspace load started.");

        var booking = _provider.GetBooking(pnr ?? "");

        if (booking == null)
        {
            ApplicationLogger.Warning(
                "Booking workspace load returned no booking.");

            MessageBox.Show(
                string.IsNullOrWhiteSpace(pnr)
                    ? "No booking has been loaded from Smartpoint yet. Open a PNR in Smartpoint and click the TT5 button, then try again."
                    : $"PNR {pnr} not found.");
            return;
        }

        ApplicationLogger.Information(
            "Booking workspace booking retrieved successfully.");

        if (booking == null)
        {
            MessageBox.Show(
                string.IsNullOrWhiteSpace(pnr)
                    ? "No booking has been loaded from Smartpoint yet. Open a PNR in Smartpoint and click the TT5 button, then try again."
                    : $"PNR {pnr} not found.");
            return;
        }

        _currentBooking = booking;

        PassengersPanel.Children.Clear();

        FlightsPanel.Children.Clear();

        TicketsGrid.ItemsSource = null;

        if (pnr != null &&
            booking.PNR != pnr.ToUpper())
        {
            MessageBox.Show(
                $"PNR {pnr} not found.");

            return;
        }
        BookingPnrText.Text =
            $"PNR: {booking.PNR}";

        BookingCreatedText.Text =
            $"Created: {booking.CreatedDate:dd MMM yyyy}";

        BookingStatusText.Text =
            GetBookingStatus(booking);
        UpdateBookingStatusAppearance(BookingStatusText.Text);

        //var referenceEngine = new ReferenceEngine();

        foreach (var passenger in booking.Passengers)
        {
            var card = new PassengerCardControl();

            card.SetData(
                passenger.FullName,
                passenger.PassengerType,
                booking.TicketHasBeenIssued
                    ? (string.IsNullOrWhiteSpace(passenger.TicketNumber)
                        ? "Issued"
                        : passenger.TicketNumber)
                    : "",
                !string.IsNullOrWhiteSpace(passenger.FrequentFlyerNumber)
                    ? $"FF: {passenger.FrequentFlyerNumber}"
                    : passenger.Email);

            PassengersPanel.Children.Add(card);
        }

        ApplicationLogger.Information(
            "Journey construction started.");

        var journeyEngine = new JourneyEngine();

        var journeys = journeyEngine.BuildJourneys(booking);

        var journeyCount = journeys.Count();
        var segmentCount = journeys.Sum(
            journey => journey.Segments.Count());

        ApplicationLogger.Information(
            $"Journey construction completed. Journey count: {journeyCount}. Flight segment count: {segmentCount}.");


        foreach (var journey in journeys)
        {
            foreach (var segment in journey.Segments)
            {
                if (segment.IsConnection)
                {
                    var layoverControl = new LayoverControl();

                    layoverControl.SetData(
                        segment.FromAirport,
                        segment.FromCity,
                        segment.FromCountry,
                        segment.LayoverDuration,
                        segment.IsStopover);

                    FlightsPanel.Children.Add(layoverControl);
                }

                ApplicationLogger.Information(
                    $"Marketing airline name from segment: {segment.MarketingAirlineName}");

                var flightCard = new FlightSegmentControl();

                flightCard.SetData(
                    _referenceEngine.GetAirlineName(segment.MarketingAirline),
                    segment.FlightNumber,
                    segment.DisplayFromAirport,
                    segment.FromAirportName,
                    segment.DisplayToAirport,
                    segment.ToAirportName,
                    segment.DepartureTime.ToString("ddd, dd MMM yyyy\nHH:mm"),
                    segment.ArrivalTime.ToString("ddd, dd MMM yyyy\nHH:mm"),
                    segment.DisplayBookingClass,
                    segment.Status,
                    segment.Aircraft,
                    segment.DepartureTerminal,
                    segment.ArrivalTerminal,
                    segment.DisplayDuration);

                FlightsPanel.Children.Add(flightCard);
            }
        }

        var flightCardCount =
            FlightsPanel.Children.OfType<FlightSegmentControl>().Count();

        var connectionControlCount =
            FlightsPanel.Children.OfType<LayoverControl>().Count();

        ApplicationLogger.Information(
            $"Flight timeline rendering completed. " +
            $"Flight cards: {flightCardCount}. " +
            $"Layover/stopover controls: {connectionControlCount}. " +
            $"Total controls: {FlightsPanel.Children.Count}.");

        var fareSettings = TravelTech.Core.Services.SettingsFileService.Load().Fare;

        // Hide the whole box when Show Fare is off, or when every line
        // has been unticked in Settings > Fare Display.
        var hasVisibleFareLine =
            fareSettings.ShowBaseFare ||
            fareSettings.ShowTaxes ||
            (fareSettings.ShowTaxBreakdown && booking.Fare.TaxBreakdown.Count > 0) ||
            (fareSettings.AllowFareEditing && fareSettings.ShowServiceCharges) ||
            fareSettings.ShowSellingFare;

        FareSummaryGroupBox.Visibility =
            fareSettings.ShowFare && hasVisibleFareLine
                ? Visibility.Visible
                : Visibility.Collapsed;

        ApplicationLogger.Information(
            $"Fare summary visibility evaluated. ShowFare: {fareSettings.ShowFare}. Visible: {FareSummaryGroupBox.Visibility == Visibility.Visible}.");

        BaseFareText.Text =
            $"Base Fare : {booking.Fare.Currency} {booking.Fare.BaseFare:N3}";
        BaseFareText.Visibility =
            fareSettings.ShowBaseFare ? Visibility.Visible : Visibility.Collapsed;

        TaxesText.Text =
            $"Taxes : {booking.Fare.Currency} {booking.Fare.Taxes:N3}";
        TaxesText.Visibility =
            fareSettings.ShowTaxes ? Visibility.Visible : Visibility.Collapsed;

        TaxBreakdownPanel.Children.Clear();
        TaxBreakdownPanel.Visibility =
            fareSettings.ShowTaxBreakdown ? Visibility.Visible : Visibility.Collapsed;

        foreach (var tax in booking.Fare.TaxBreakdown)
        {
            TaxBreakdownPanel.Children.Add(new TextBlock
            {
                Text = $"{tax.Code} : {booking.Fare.Currency} {tax.Amount:N3}",
                FontSize = 11,
                Foreground = System.Windows.Media.Brushes.Gray
            });
        }

        //ServiceChargeText.Text =
        //$"Service Charge : {booking.Fare.Currency} {booking.Fare.ServiceCharge:N3}";

        // Same markup calculation as the Preview generators
        // (ItineraryPdfOptions.CalculateMarkupAmount) - kept in sync
        // manually since this panel doesn't share that class directly,
        // but the formula and settings source are identical: original
        // booking.Fare.TotalFare is never modified, markup is calculated
        // on top of it separately. Shown as a line item alongside Base
        // Fare/Taxes (not a separate block after the total), with the
        // final total switching to "Selling Fare" when editing is on -
        // matches Preview's layout exactly.
        if (fareSettings.AllowFareEditing)
        {
            var markupAmount = fareSettings.MarkupType == TravelTech.Shared.Models.MarkupType.Percentage
                ? booking.Fare.TotalFare * (fareSettings.MarkupValue / 100m)
                : fareSettings.MarkupValue;

            var finalTotal = booking.Fare.TotalFare + markupAmount;

            var markupLabel = fareSettings.MarkupType == TravelTech.Shared.Models.MarkupType.Percentage
                ? $"Service Charges ({fareSettings.MarkupValue:0.##}%)"
                : "Service Charges";

            MarkupText.Text = $"{markupLabel} : {booking.Fare.Currency} {markupAmount:N3}";
            MarkupText.Visibility =
                fareSettings.ShowServiceCharges ? Visibility.Visible : Visibility.Collapsed;

            TotalFareText.Text = $"Selling Fare : {booking.Fare.Currency} {finalTotal:N3}";
            TotalFareText.Foreground = System.Windows.Media.Brushes.RoyalBlue;
        }
        else
        {
            TotalFareText.Text =
                $"Total Fare : {booking.Fare.Currency} {booking.Fare.TotalFare:N3}";
            TotalFareText.Foreground = System.Windows.Media.Brushes.Black;

            MarkupText.Visibility = Visibility.Collapsed;
        }

        // Final line: "Selling Fare" with fare editing on, "Total Fare" off.
        TotalFareText.Visibility =
            fareSettings.ShowSellingFare ? Visibility.Visible : Visibility.Collapsed;

        TicketsGrid.ItemsSource =
            booking.Tickets;

        RemarksGrid.ItemsSource =
            booking.Remarks;

        ContactsGrid.ItemsSource =
            booking.Contacts;

        ServicesGrid.ItemsSource =
            booking.Services;

        AncillaryGrid.ItemsSource =
            booking.Emds;

        ApplicationLogger.Information(
            $"Booking screen data rendered. " +
            $"Passengers: {PassengersPanel.Children.Count}. " +
            $"Tickets: {TicketsGrid.Items.Count}. " +
            $"Remarks: {RemarksGrid.Items.Count}. " +
            $"Contacts: {ContactsGrid.Items.Count}. " +
            $"Services: {ServicesGrid.Items.Count}. " +
            $"Ancillary items: {AncillaryGrid.Items.Count}.");

        ApplicationLogger.Information(
            "Booking workspace rendering completed successfully.");
    }

    private static string GetBookingStatus(TravelTech.Shared.Models.BookingModel booking) =>
        TravelTech.Shared.Models.BookingStatusHelper.GetStatus(booking);

    private void UpdateBookingStatusAppearance(string status)
    {
        switch (status.ToUpperInvariant())
        {
            case "CONFIRMED":
                BookingStatusBorder.Background =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(220, 252, 231));
                BookingStatusText.Foreground =
                    System.Windows.Media.Brushes.DarkGreen;
                break;

            case "SCHEDULE CHANGE":
                BookingStatusBorder.Background =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(254, 243, 199));
                BookingStatusText.Foreground =
                    System.Windows.Media.Brushes.DarkOrange;
                break;

            case "CANCELLED":
                BookingStatusBorder.Background =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(254, 226, 226));
                BookingStatusText.Foreground =
                    System.Windows.Media.Brushes.DarkRed;
                break;

            case "MIXED STATUS":
                BookingStatusBorder.Background =
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(219, 234, 254));
                BookingStatusText.Foreground =
                    System.Windows.Media.Brushes.DarkBlue;
                break;

            default:
                BookingStatusBorder.Background =
                    System.Windows.Media.Brushes.LightGray;
                BookingStatusText.Foreground =
                    System.Windows.Media.Brushes.Black;
                break;
        }
    }

    private void LoadBooking_Click(object sender, RoutedEventArgs e)
    {
        LoadBooking();
    }

    public void ReloadCurrentBooking()
    {
        LoadBooking();
    }

    private void PreviewButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentBooking == null)
        {
            MessageBox.Show(
                "Load a PNR first before previewing the itinerary.",
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var previewWindow = new ItineraryPreviewWindow(_currentBooking)
        {
            Owner = System.Windows.Window.GetWindow(this)
        };

        previewWindow.ShowDialog();
    }
}