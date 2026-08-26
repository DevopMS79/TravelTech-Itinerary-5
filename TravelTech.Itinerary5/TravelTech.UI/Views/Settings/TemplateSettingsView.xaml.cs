using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views.Settings
{
    // Thin wrapper adding a per-item IsSelected flag for the radio button
    // binding, without needing INotifyPropertyChanged plumbing on the
    // shared TemplateInfo model itself.
    public class SelectableTemplateInfo : INotifyPropertyChanged
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public partial class TemplateSettingsView : UserControl
    {
        private List<SelectableTemplateInfo> _templates = new();

        public TemplateSettingsView()
        {
            InitializeComponent();

            LoadSettings();
        }

        private void LoadSettings()
        {
            var settings = SettingsFileService.Load();

            _templates = TemplateCatalog.Templates
                .Select(t => new SelectableTemplateInfo
                {
                    Id = t.Id,
                    Name = t.Name,
                    Description = t.Description,
                    IsSelected = t.Id == settings.Template.DefaultTemplateId
                })
                .ToList();

            TemplateList.ItemsSource = _templates;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _templates.FirstOrDefault(t => t.IsSelected)
                ?? _templates.FirstOrDefault();

            if (selected == null)
                return;

            var settings = SettingsFileService.Load();
            settings.Template.DefaultTemplateId = selected.Id;
            SettingsFileService.Save(settings);

            StatusText.Text = $"'{selected.Name}' saved as the default template.";
            StatusText.Foreground = System.Windows.Media.Brushes.Green;
        }
    }
}