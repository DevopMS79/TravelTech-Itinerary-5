using System;
using System.Windows.Controls;

namespace TravelTech.UI.Controls;

public partial class LayoverControl : UserControl
{
    public LayoverControl()
    {
        InitializeComponent();
    }

    public void SetData(string airport, TimeSpan duration)
    {
        AirportText.Text = airport;

        DurationText.Text =
            $"{(int)duration.TotalHours}h {duration.Minutes}m";
    }
}