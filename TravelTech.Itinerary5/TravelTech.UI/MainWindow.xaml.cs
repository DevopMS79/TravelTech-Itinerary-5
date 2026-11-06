using System.Windows;
using TravelTech.UI.Views;
using TravelTech.UI.Views.Developer;

namespace TravelTech.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        DeveloperButton.Visibility =
            TravelTech.Core.Services.DeveloperModeService.Enabled
                ? Visibility.Visible
                : Visibility.Collapsed;

        MainContent.Content = new DashboardView();
    }

    private void DashboardButton_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = new DashboardView();
    }

    private void BookingsButton_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = new BookingWorkspaceView();
    }

    private void TemplatesButton_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = new TemplatesView();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = new SettingsView();
    }

    private void DeveloperButton_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = new ReferenceDataView();
    }

    // Called from App.xaml.cs whenever CurrentBooking.json changes (TT5
    // clicked in Smartpoint - either this app just launched fresh, or it
    // was already running and this is a re-click for the same or a
    // different PNR). If the Bookings screen isn't already showing,
    // switch to a fresh one first - otherwise just reload into the one
    // that's already there, so the user doesn't lose their place if they
    // happened to be on a different screen for some other reason.
    public void ReloadCurrentBooking()
    {
        if (MainContent.Content is not BookingWorkspaceView bookingView)
        {
            bookingView = new BookingWorkspaceView();
            MainContent.Content = bookingView;
        }

        bookingView.ReloadCurrentBooking();
    }
}