using System;
using System.Windows.Controls;

namespace TravelTech.UI.Controls;

public partial class LayoverControl : UserControl
{
    public LayoverControl()
    {
        InitializeComponent();
    }

    public void SetData(
    string airport,
    string city,
    string country,
    TimeSpan duration)
    {
        AirportText.Text =
            string.IsNullOrWhiteSpace(city)
                ? airport
                : $"{airport} - {city} ({country})";

        DurationText.Text =
            $"{(int)duration.TotalHours}h {duration.Minutes}m";
    }
}