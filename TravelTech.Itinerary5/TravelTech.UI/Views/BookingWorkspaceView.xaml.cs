using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Providers;
//using TravelTech.Core.SampleData;
using TravelTech.Core.Services;
using TravelTech.UI.Controls;
using System.Linq;

namespace TravelTech.UI.Views;

public partial class BookingWorkspaceView : UserControl
{
    private readonly IBookingProvider _provider;

    public BookingWorkspaceView()
    {
        InitializeComponent();

        _provider = ProviderFactory.Create();

        // Wait for the user to enter a PNR.
    }

    private void LoadBooking(string? pnr = null)
    {
        var booking = _provider.GetBooking(pnr ?? "");

        if (booking == null)
{
    MessageBox.Show($"PNR {pnr} not found.");
    return;
}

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

        foreach (var passenger in booking.Passengers)
        {
            var card = new PassengerCardControl();

            card.SetData(
                $"{passenger.FirstName} {passenger.LastName}",
                passenger.PassengerType,
                passenger.TicketNumber,
                passenger.Email);

            PassengersPanel.Children.Add(card);
        }

        foreach (var segment in booking.Segments)
        {
            var flightCard = new FlightSegmentControl();

            flightCard.SetData(
                segment.MarketingAirline,
                segment.FlightNumber,
                segment.FromAirport,
                segment.ToAirport,
                segment.DepartureTime.ToString("dd MMM yyyy\nHH:mm"),
                segment.ArrivalTime.ToString("dd MMM yyyy\nHH:mm"),
                segment.BookingClass,
                segment.Status,
                segment.Aircraft,
                segment.DepartureTerminal,
                segment.ArrivalTerminal,
                segment.DisplayDuration);

            FlightsPanel.Children.Add(flightCard);
        }

        BaseFareText.Text =
            $"Base Fare : {booking.Fare.BaseFare}";

        TaxesText.Text =
            $"Taxes : {booking.Fare.Taxes}";

        ServiceChargeText.Text =
            $"Service Charge : {booking.Fare.ServiceCharge}";

        TotalFareText.Text =
            $"Total Fare : {booking.Fare.TotalFare}";

        TicketsGrid.ItemsSource =
            booking.Tickets;

        RemarksGrid.ItemsSource =
            booking.Remarks;

        ContactsGrid.ItemsSource =
            booking.Contacts;

        ServicesGrid.ItemsSource =
            booking.Services;
    }

    private static string GetBookingStatus(TravelTech.Shared.Models.BookingModel booking)
    {
        if (booking.Segments.Count == 0)
            return "NO FLIGHTS";

        var statuses = booking.Segments
            .Select(s => s.Status?.Trim().ToUpper())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .ToList();

        if (statuses.Count == 0)
            return "UNKNOWN";

        if (statuses.All(s => s == "HK"))
            return "CONFIRMED";

        if (statuses.All(s => s == "HX"))
            return "CANCELLED";

        if (statuses.Any(s => s == "TK"))
            return "SCHEDULE CHANGE";

        if (statuses.Any(s => s == "UC"))
            return "UNABLE TO CONFIRM";

        if (statuses.Any(s => s == "NO"))
            return "NO ACTION";

        if (statuses.Count > 1)
            return "MIXED STATUS";

        return statuses[0]!;
    }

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
        if (string.IsNullOrWhiteSpace(PnrTextBox.Text))
        {
            MessageBox.Show("Please enter a PNR.");
            return;
        }

        LoadBooking(PnrTextBox.Text.Trim().ToUpper());
    }
}