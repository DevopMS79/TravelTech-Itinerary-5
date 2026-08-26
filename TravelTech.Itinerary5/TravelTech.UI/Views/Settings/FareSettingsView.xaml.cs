using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views.Settings
{
    public partial class FareSettingsView : UserControl
    {
        public FareSettingsView()
        {
            InitializeComponent();

            LoadSettings();
        }

        private void LoadSettings()
        {
            var fare = SettingsFileService.Load().Fare;

            ShowFareRadio.IsChecked = fare.ShowFare;
            HideFareRadio.IsChecked = !fare.ShowFare;

            AllowFareEditingCheckBox.IsChecked = fare.AllowFareEditing;

            FixedAmountRadio.IsChecked = fare.MarkupType == MarkupType.FixedAmount;
            PercentageRadio.IsChecked = fare.MarkupType == MarkupType.Percentage;

            MarkupValueTextBox.Text = fare.MarkupValue.ToString("0.00");

            UpdateMarkupPanelEnabled();
        }

        // Markup controls stay visible but greyed out/disabled until
        // Allow Fare Editing is checked, per the requested layout.
        private void AllowFareEditingCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            UpdateMarkupPanelEnabled();
        }

        private void UpdateMarkupPanelEnabled()
        {
            MarkupPanel.IsEnabled = AllowFareEditingCheckBox.IsChecked == true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var settings = SettingsFileService.Load();

            settings.Fare.ShowFare = ShowFareRadio.IsChecked == true;
            settings.Fare.AllowFareEditing = AllowFareEditingCheckBox.IsChecked == true;

            settings.Fare.MarkupType =
                PercentageRadio.IsChecked == true
                    ? MarkupType.Percentage
                    : MarkupType.FixedAmount;

            settings.Fare.MarkupValue =
                decimal.TryParse(MarkupValueTextBox.Text.Trim(), out var markup)
                    ? markup
                    : 0m;

            SettingsFileService.Save(settings);

            StatusText.Text = "Fare settings saved successfully.";
            StatusText.Foreground = System.Windows.Media.Brushes.Green;
        }
    }
}