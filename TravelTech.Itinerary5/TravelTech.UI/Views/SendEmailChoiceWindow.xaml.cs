using System.Windows;

namespace TravelTech.UI.Views;

public enum SendEmailChoice
{
    Cancelled,
    Outlook,
    Smtp
}

public partial class SendEmailChoiceWindow : Window
{
    public SendEmailChoice Choice { get; private set; } = SendEmailChoice.Cancelled;

    public SendEmailChoiceWindow()
    {
        InitializeComponent();
    }

    private void OutlookButton_Click(object sender, RoutedEventArgs e)
    {
        Choice = SendEmailChoice.Outlook;
        DialogResult = true;
    }

    private void SmtpButton_Click(object sender, RoutedEventArgs e)
    {
        Choice = SendEmailChoice.Smtp;
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Choice = SendEmailChoice.Cancelled;
        DialogResult = false;
    }
}