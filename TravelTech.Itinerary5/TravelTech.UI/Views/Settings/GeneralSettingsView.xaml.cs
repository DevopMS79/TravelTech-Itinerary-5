using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views.Settings;

public partial class GeneralSettingsView : UserControl
{
    public GeneralSettingsView()
    {
        InitializeComponent();

        LoadSettings();
    }

    private void LoadSettings()
    {
        var settings = SettingsFileService.Load();

        AgencyNameTextBox.Text =
            settings.Agency.AgencyName;

        AddressTextBox.Text =
            settings.Agency.Address;

        PhoneTextBox.Text =
            settings.Agency.Phone;

        EmailTextBox.Text =
            settings.Agency.Email;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var settings = SettingsFileService.Load();

        settings.Agency.AgencyName =
            AgencyNameTextBox.Text;

        settings.Agency.Address =
            AddressTextBox.Text;

        settings.Agency.Phone =
            PhoneTextBox.Text;

        settings.Agency.Email =
            EmailTextBox.Text;

        SettingsFileService.Save(settings);

        MessageBox.Show(
            "Settings saved successfully.",
            "TravelTech",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}