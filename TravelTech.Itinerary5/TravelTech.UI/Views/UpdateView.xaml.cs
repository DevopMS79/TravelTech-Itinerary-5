using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using TravelTech.UI.Services;
using TravelTech.Updater;

namespace TravelTech.UI.Views;

public partial class UpdateView : UserControl
{
    private UpdateManifest? _manifest;
    private bool _busy;
    private bool _checkedOnce;

    public UpdateView()
    {
        InitializeComponent();

        CurrentVersionText.Text = "Installed version: " + AppVersion.Display;

        Loaded += async (_, _) =>
        {
            if (_checkedOnce)
            {
                return;
            }

            _checkedOnce = true;
            await CheckAsync();
        };
    }

    private async void CheckButton_Click(object sender, RoutedEventArgs e)
    {
        await CheckAsync();
    }

    private async Task CheckAsync()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        CheckButton.IsEnabled = false;
        UpdateNowButton.Visibility = Visibility.Collapsed;
        ReleaseNotesText.Visibility = Visibility.Collapsed;
        DownloadProgress.Visibility = Visibility.Collapsed;

        StatusTitle.Text = "Checking for updates...";
        StatusDetail.Text = "";

        try
        {
            var result = await UpdateService.CheckForUpdateAsync(AppVersion.Current);

            switch (result.Status)
            {
                case UpdateStatus.UpdateAvailable:

                    _manifest = result.Manifest;

                    StatusTitle.Text = "A new update is available.";
                    StatusDetail.Text =
                        "Current version: " + result.CurrentVersion +
                        Environment.NewLine +
                        "New version: " + result.LatestVersion +
                        Environment.NewLine + Environment.NewLine +
                        "Please close Smartpoint before updating.";

                    if (!string.IsNullOrWhiteSpace(result.Manifest?.ReleaseNotes))
                    {
                        ReleaseNotesText.Text = "What's new:" + Environment.NewLine +
                                                result.Manifest!.ReleaseNotes;
                        ReleaseNotesText.Visibility = Visibility.Visible;
                    }

                    UpdateNowButton.IsEnabled = true;
                    UpdateNowButton.Visibility = Visibility.Visible;
                    break;

                case UpdateStatus.UpToDate:

                    _manifest = null;

                    StatusTitle.Text = "No new updates available.";
                    StatusDetail.Text = "Your application is up to date.";
                    break;

                default:

                    _manifest = null;

                    StatusTitle.Text = "Could not check for updates.";
                    StatusDetail.Text =
                        "Please check your internet connection and try again." +
                        Environment.NewLine + result.Error;
                    break;
            }
        }
        finally
        {
            _busy = false;
            CheckButton.IsEnabled = true;
        }
    }

    private async void UpdateNowButton_Click(object sender, RoutedEventArgs e)
    {
        if (_manifest == null || _busy)
        {
            return;
        }

        _busy = true;
        UpdateNowButton.IsEnabled = false;
        CheckButton.IsEnabled = false;

        DownloadProgress.Value = 0;
        DownloadProgress.Visibility = Visibility.Visible;
        StatusTitle.Text = "Downloading update...";

        try
        {
            var progress = new Progress<double>(p => DownloadProgress.Value = p);

            var installerPath = await UpdateService.DownloadInstallerAsync(_manifest, progress);

            StatusTitle.Text = "Starting installer...";

            Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                UseShellExecute = true
            });

            // The installer replaces this application, so close it.
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            StatusTitle.Text = "The update could not be installed.";
            StatusDetail.Text = ex.Message;
            DownloadProgress.Visibility = Visibility.Collapsed;
            UpdateNowButton.IsEnabled = true;
            _busy = false;
            CheckButton.IsEnabled = true;
        }
    }
}