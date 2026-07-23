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

        if (string.IsNullOrWhiteSpace(ticket))
        {
            TicketText.Text = $"{passengerType} • Ticket Not Issued";
        }
        else if (ticket == "Issued")
        {
            TicketText.Text = $"{passengerType} • Ticket to be Issued";
        }
        else
        {
            TicketText.Text = $"{passengerType} • Ticket: {ticket}";
        }

        EmailText.Text =
            string.IsNullOrWhiteSpace(email)
                ? "No email available"
                : email;
    }
}