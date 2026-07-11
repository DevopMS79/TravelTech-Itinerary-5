using System.Windows.Controls;

namespace TravelTech.UI.Controls;

public partial class FlightSegmentControl : UserControl
{
    public FlightSegmentControl()
    {
        InitializeComponent();
    }

    public void SetData(
    string airline,
    string flightNumber,
    string from,
    string to,
    string departure,
    string arrival,
    string bookingClass,
    string status,
    string aircraft,
    string departureTerminal,
    string arrivalTerminal,
    string duration)
    {
        AirlineText.Text = airline;

        FlightNumberText.Text = $"Flight {flightNumber}";

        DepartureAirportText.Text = from;

        ArrivalAirportText.Text = to;

        DepartureTimeText.Text = departure;

        ArrivalTimeText.Text = arrival;

        BookingClassText.Text =
            string.IsNullOrWhiteSpace(bookingClass)
                ? "Class : --"
                : $"Class : {bookingClass}";

        StatusText.Text =
            string.IsNullOrWhiteSpace(status)
                ? "Status : --"
                : $"Status : {status}";

        AircraftText.Text =
            string.IsNullOrWhiteSpace(aircraft)
                ? "Aircraft : --"
                : $"Aircraft : {aircraft}";

        DepartureTerminalText.Text =
            string.IsNullOrWhiteSpace(departureTerminal)
                ? ""
                : $"Terminal {departureTerminal}";

        ArrivalTerminalText.Text =
            string.IsNullOrWhiteSpace(arrivalTerminal)
                ? ""
                : $"Terminal {arrivalTerminal}";

        DurationText.Text =
            $"Duration : {duration}";
    }
}