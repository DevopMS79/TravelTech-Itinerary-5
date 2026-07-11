using System.Windows.Controls;

namespace TravelTech.UI.Controls;

public partial class PassengerCardControl : UserControl
{
    public PassengerCardControl()
    {
        InitializeComponent();
    }

    public void SetData(
        string name,
        string passengerType,
        string ticket,
        string email)
    {
        PassengerNameText.Text = name;

        if (string.IsNullOrWhiteSpace(passengerType))
            passengerType = "Passenger";

        TicketText.Text =
            string.IsNullOrWhiteSpace(ticket)
                ? $"{passengerType} • Ticket Not Issued"
                : $"{passengerType} • Ticket: {ticket}";

        EmailText.Text =
            string.IsNullOrWhiteSpace(email)
                ? "No email available"
                : email;
    }
}