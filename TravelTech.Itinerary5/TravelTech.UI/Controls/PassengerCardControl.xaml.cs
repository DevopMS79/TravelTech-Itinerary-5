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
        string ticket,
        string email)
    {
        PassengerNameText.Text = name;
        TicketText.Text = $"Ticket: {ticket}";
        EmailText.Text = email;
    }
}