using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Providers;
//using TravelTech.Core.SampleData;
using TravelTech.Core.Services;
using TravelTech.UI.Controls;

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
            "CONFIRMED";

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