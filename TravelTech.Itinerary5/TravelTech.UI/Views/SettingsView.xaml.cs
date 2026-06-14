using System.Windows;
using System.Windows.Controls;
using TravelTech.UI.Views.Settings;

namespace TravelTech.UI.Views
{
    /// <summary>
    /// Interaction logic for SettingsView.xaml
    /// </summary>
    public partial class SettingsView : UserControl
    {
        public SettingsView()
        {
            InitializeComponent();

            SettingsContent.Content = new GeneralSettingsView();
        }
        private void GeneralButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsContent.Content = new GeneralSettingsView();
        }

        private void BrandingButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsContent.Content = new BrandingSettingsView();
        }

        private void FareButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsContent.Content = new FareSettingsView();
        }

        private void TemplateButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsContent.Content = new TemplateSettingsView();
        }

        private void EmailButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsContent.Content = new EmailSettingsView();
        }

        private void PdfButton_Click(object sender, RoutedEventArgs e)
        {
            SettingsContent.Content = new PdfSettingsView();
        }

    }
}
