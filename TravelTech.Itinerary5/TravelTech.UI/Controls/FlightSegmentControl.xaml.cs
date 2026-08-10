using System.Threading.Tasks;
using System.Windows.Controls;
using TravelTech.UI.Services;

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
    string fromAirportName,
    string to,
    string toAirportName,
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

        var airlineLogo =
            AirlineLogoResolver.GetLogo(airline);

        AirlineLogoImage.Source = airlineLogo;

        if (airlineLogo == null)
        {
            _ = LoadAirlineLogoAsync(airline);
        }

        FlightNumberText.Text = $"Flight {flightNumber}";

        DepartureAirportText.Text = from;

        DepartureAirportNameText.Text =
            string.IsNullOrWhiteSpace(fromAirportName)
                ? ""
                : $"{fromAirportName}";

        DepartureAirportNameText.Text =
            string.IsNullOrWhiteSpace(fromAirportName)
                ? ""
                : $"{fromAirportName}";

        ArrivalAirportText.Text = to;

        ArrivalAirportNameText.Text =
            string.IsNullOrWhiteSpace(toAirportName)
                ? ""
                : $"{toAirportName}";

        ArrivalTerminalText.Text =
            string.IsNullOrWhiteSpace(toAirportName)
                ? ""
                : $"{toAirportName}";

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

    private async Task LoadAirlineLogoAsync(string airline)
    {
        try
        {
            string? airlineCode =
                AirlineLogoResolver.GetAirlineCode(airline);

            if (string.IsNullOrWhiteSpace(airlineCode))
                return;

            var logoService =
                new AirlineLogoService();

            var logo =
                await logoService.DownloadAndCacheLogoAsync(
                    airlineCode);

            if (logo == null)
                return;

            if (!Dispatcher.CheckAccess())
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    AirlineLogoImage.Source = logo;
                });
            }
            else
            {
                AirlineLogoImage.Source = logo;
            }
        }
        catch
        {
            // Logo failure must never affect the flight card.
        }
    }
}