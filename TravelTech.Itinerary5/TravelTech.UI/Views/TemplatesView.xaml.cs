using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views
{
    // Display wrapper for one row in this screen - adds the computed
    // "is this the current default" bits the XAML binds to, without
    // touching the shared TemplateInfo/TemplateCatalog model itself.
    public class TemplateDisplayItem
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public bool IsDefault { get; set; }

        public Visibility IsDefaultVisibility =>
            IsDefault ? Visibility.Visible : Visibility.Collapsed;

        // Already the default - no point re-clicking "Set as Default"
        // on the same one.
        public bool CanSetDefault => !IsDefault;
    }

    public partial class TemplatesView : UserControl
    {
        public TemplatesView()
        {
            InitializeComponent();

            LoadTemplates();
        }

        private void LoadTemplates()
        {
            var settings = SettingsFileService.Load();

            var items = TemplateCatalog.Templates
                .Select(t => new TemplateDisplayItem
                {
                    Id = t.Id,
                    Name = t.Name,
                    Description = t.Description,
                    IsDefault = t.Id == settings.Template.DefaultTemplateId
                })
                .ToList();

            TemplateList.ItemsSource = items;
        }

        private void SetAsDefaultButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string templateId)
                return;

            var settings = SettingsFileService.Load();
            settings.Template.DefaultTemplateId = templateId;
            SettingsFileService.Save(settings);

            var templateName = TemplateCatalog.GetById(templateId).Name;
            StatusText.Text = $"'{templateName}' is now the default template.";

            // Refresh so the badge/button state updates immediately
            // without needing to leave and come back to this screen.
            LoadTemplates();
        }
    }
}