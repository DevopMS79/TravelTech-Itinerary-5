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
        TimeSpan duration,
        bool isStopover)
    {
        AirportText.Text =
            string.IsNullOrWhiteSpace(city)
                ? airport
                : $"{airport} - {city} ({country})";

        if (isStopover)
        {
            DurationText.Text =
                $"{duration.Days}d {duration.Hours}h {duration.Minutes}m";
        }
        else
        {
            DurationText.Text =
                $"{(int)duration.TotalHours}h {duration.Minutes}m";
        }

        TitleText.Text = isStopover
            ? "Stopover"
            : "Layover";
    }
}