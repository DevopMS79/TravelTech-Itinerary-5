using System.Windows;
using TravelTech.UI.Views;

namespace TravelTech.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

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
}