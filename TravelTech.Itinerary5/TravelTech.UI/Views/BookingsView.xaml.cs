using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Controls;
using TravelTech.Core.SampleData;
using TravelTech.UI.Controls;

namespace TravelTech.UI.Views;

public partial class BookingView : UserControl
{
    public BookingView()
    {
        InitializeComponent();

        LoadBooking();
    }

    private void LoadBooking()
    {
        var booking = SampleBookingFactory.Create();

        PnrText.Text =
            $"PNR: {booking.PNR}";

        foreach (var passenger in booking.Passengers)
        {
            PassengersList.Items.Add(
                $"{passenger.Title} {passenger.FirstName} {passenger.LastName}");
        }

        foreach (var segment in booking.Segments)
        {
            var control = new FlightSegmentControl();

            control.SetData(
                segment.FromAirport,
                segment.ToAirport,
                segment.DepartureTime.ToString("dd MMM yyyy HH:mm"),
                segment.ArrivalTime.ToString("dd MMM yyyy HH:mm"));

            FlightsPanel.Children.Add(control);
        }

        BaseFareText.Text =
            $"Base Fare: {booking.Fare.BaseFare:C}";

        TaxesText.Text =
            $"Taxes: {booking.Fare.Taxes:C}";

        ServiceChargeText.Text =
            $"Service Charge: {booking.Fare.ServiceCharge:C}";

        TotalFareText.Text =
            $"Total Fare: {booking.Fare.TotalFare:C}";
    }
}
