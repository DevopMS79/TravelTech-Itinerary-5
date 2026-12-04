using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views.Settings;

public partial class GeneralSettingsView : UserControl
{
    // Where we keep our own copy of the chosen logo file, independent of
    // wherever the user originally picked it from.
    private static readonly string LogoStorageFolder =
        Path.Combine(
            ApplicationFolderService.BasePath,
            "Settings",
            "Logo");

    public GeneralSettingsView()
    {
        InitializeComponent();

        LoadSettings();
    }

    private void LoadSettings()
    {
        var settings = SettingsFileService.Load();

        EnableDiagnosticLoggingCheckBox.IsChecked =
            settings.EnableDiagnosticLogging;

        AgencyNameTextBox.Text =
            settings.Agency.AgencyName;

        AddressTextBox.Text =
            settings.Agency.Address;

        PhoneTextBox.Text =
            settings.Agency.Phone;

        EmailTextBox.Text =
            settings.Agency.Email;

        LoadLogoPreview(settings.Agency.LogoFilePath);

        switch (settings.Agency.LogoAlignment)
        {
            //case LogoAlignment.Center:
                //LogoAlignCenterRadio.IsChecked = true;
                //break;
            case LogoAlignment.Right:
                LogoAlignRightRadio.IsChecked = true;
                break;
            default:
                LogoAlignLeftRadio.IsChecked = true;
                break;
        }
    }

    private void LoadLogoPreview(string logoFilePath)
    {
        if (string.IsNullOrWhiteSpace(logoFilePath) || !File.Exists(logoFilePath))
        {
            LogoPreviewImage.Source = null;
            return;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(logoFilePath, UriKind.Absolute);
            bitmap.EndInit();

            LogoPreviewImage.Source = bitmap;
        }
        catch
        {
            // A corrupted/missing logo file shouldn't block the rest of
            // the settings screen from working.
            LogoPreviewImage.Source = null;
        }
    }

    private void LogoBrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
            Title = "Choose Agency Logo"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            Directory.CreateDirectory(LogoStorageFolder);

            // Keep our own stable copy, named after the extension only -
            // a single logo at a time, so re-choosing just replaces it.
            var extension = Path.GetExtension(dialog.FileName);
            var storedPath = Path.Combine(LogoStorageFolder, "agency-logo" + extension);

            ApplicationLogger.Debug("Agency logo copy started.");

            File.Copy(dialog.FileName, storedPath, overwrite: true);

            ApplicationLogger.Information(
                "Agency logo copied successfully.");

            LoadLogoPreview(storedPath);

            // Stored on the model immediately so a Remove click right
            // after Browse (without hitting Save first) still has
            // somewhere consistent to read from - actual persistence to
            // disk still only happens on Save, same as every other field
            // on this screen.
            _pendingLogoPath = storedPath;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Could not save the selected logo: " + ex.Message,
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void LogoRemoveButton_Click(object sender, RoutedEventArgs e)
    {
        LogoPreviewImage.Source = null;
        _pendingLogoPath = "";
    }

    // Tracks a logo change made during this screen's lifetime, since the
    // preview Image control itself doesn't carry a file path we can read
    // back out. Starts as null (meaning "no change made - use whatever
    // was already saved") rather than "" (meaning "explicitly cleared"),
    // so opening this screen and clicking Save without touching the logo
    // doesn't wipe out an existing one.
    private string? _pendingLogoPath;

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

        if (_pendingLogoPath != null)
        {
            settings.Agency.LogoFilePath = _pendingLogoPath;
        }

        settings.Agency.LogoAlignment =
            //LogoAlignCenterRadio.IsChecked == true ? LogoAlignment.Center :
            LogoAlignRightRadio.IsChecked == true ? LogoAlignment.Right :
            LogoAlignment.Left;

        settings.EnableDiagnosticLogging =
            EnableDiagnosticLoggingCheckBox.IsChecked == true;

        ApplicationLogger.SetDiagnosticLogging(
            settings.EnableDiagnosticLogging);

        SettingsFileService.Save(settings);

        MessageBox.Show(
            "Settings saved successfully.",
            "TravelTech",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}