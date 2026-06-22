using System.Windows.Controls;
using TravelTech.Core.SampleData;
using TravelTech.UI.Controls;

namespace TravelTech.UI.Views;

public partial class BookingWorkspaceView : UserControl
{
    public BookingWorkspaceView()
    {
        InitializeComponent();

        LoadBooking();
    }

    private void LoadBooking()
    {
        var booking = SampleBookingFactory.Create();
        BookingPnrText.Text =
            $"PNR: {booking.PNR}";

        BookingCreatedText.Text =
            $"Created: {booking.CreatedDate:dd MMM yyyy}";

        BookingStatusText.Text =
            "CONFIRMED";

        foreach (var passenger in booking.Passengers)
        {
            PassengersList.Items.Add(
                $"{passenger.Title} {passenger.FirstName} {passenger.LastName}");
        }

        foreach (var segment in booking.Segments)
        {
            var flightCard = new FlightSegmentControl();

            flightCard.SetData(
                segment.FromAirport,
                segment.ToAirport,
                segment.DepartureTime.ToString("dd MMM HH:mm"),
                segment.ArrivalTime.ToString("dd MMM HH:mm"));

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
    }
}