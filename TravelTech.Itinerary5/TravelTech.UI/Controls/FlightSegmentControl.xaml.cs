using System.Windows.Controls;

namespace TravelTech.UI.Controls;

public partial class FlightSegmentControl : UserControl
{
    public FlightSegmentControl()
    {
        InitializeComponent();
    }

    public void SetData(
        string from,
        string to,
        string departure,
        string arrival)
    {
        DepartureAirportText.Text = from;
        ArrivalAirportText.Text = to;

        DepartureTimeText.Text = departure;
        ArrivalTimeText.Text = arrival;
    }
}