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
}