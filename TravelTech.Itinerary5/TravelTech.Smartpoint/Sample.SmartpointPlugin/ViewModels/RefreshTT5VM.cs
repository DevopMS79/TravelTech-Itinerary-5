namespace Sample.SmartpointPlugin.ViewModels
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Windows.Input;

    using Travelport.MvvmHelper;
    using Travelport.MvvmHelper.ViewModels;
    using Travelport.Smartpoint.Helpers.PNR;

    using TravelTech.Smartpoint.Services;

    // Deliberately does NOT hook OnBookingFileDisplayed - that event fires
    // on nearly every PNR action (sell a segment, add a remark, redisplay,
    // etc.), which was causing TT5's export (and everything it triggers -
    // ETicketRetrieval, AirAvailability, etc.) to run far more often than
    // an agent actually needs it, slowing down normal Smartpoint work.
    // This button reads whatever PNR is on screen only at the moment of
    // the click.
    public class RefreshTT5VM : ViewModelBase
    {
        private readonly BookingService _bookingService = new BookingService();

        // Development path: the Debug build of TravelTech.UI. Only used when
        // TT5 has not been installed with the installer.
        private const string DevUiExePath =
            @"C:\Projects\MSTech\TravelTech-Itinerary-5\TravelTech.Itinerary5\TravelTech.UI\bin\Debug\net8.0-windows\Traveltech Itinerary V5.exe";

        private const string UiExeName = "Traveltech Itinerary V5.exe";

        // The installer writes HKLM\SOFTWARE\TravelTech\Itinerary5\InstallPath.
        // Smartpoint may run as a 32-bit process, so the 64-bit registry
        // view is requested explicitly.
        private static string ResolveTravelTechUiExePath()
        {
            try
            {
                using (var baseKey = Microsoft.Win32.RegistryKey.OpenBaseKey(
                    Microsoft.Win32.RegistryHive.LocalMachine,
                    Microsoft.Win32.RegistryView.Registry64))
                using (var key = baseKey.OpenSubKey(@"SOFTWARE\TravelTech\Itinerary5"))
                {
                    var installPath = key?.GetValue("InstallPath") as string;

                    if (!string.IsNullOrWhiteSpace(installPath))
                    {
                        var installed = Path.Combine(installPath, UiExeName);

                        if (File.Exists(installed))
                            return installed;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("TT5: install path lookup failed - " + ex.Message);
            }

            return DevUiExePath;
        }

        private const string ProcessName = "Traveltech Itinerary V5";

        private RelayCommand _refreshCommand;

        public ICommand RefreshCommand
        {
            get
            {
                return _refreshCommand ?? (_refreshCommand = new RelayCommand(a => Refresh()));
            }
        }

        private void Refresh()
        {                       
            // Now used from CustomToolbar, which is always visible - unlike the
            // old PNR-toolbar version, this can be clicked with no PNR on screen
            // at all, so BookingFile may be null.
            var pnrViewer = PnrHelper.Instance.CurrentPnrViewerControl;

            if (pnrViewer?.BookingFile == null)
                return;

            _bookingService.SetCurrentBooking(pnrViewer.BookingFile);

            OpenOrRefreshTravelTechUi();
        }

        // Deliberately does NOT reach into TravelTech.UI's window from
        // outside (P/Invoke SetForegroundWindow etc.) - that approach hit
        // real problems earlier (COM-hang-style issues, similar to what
        // "New Outlook" automation ran into). Instead: TravelTech.UI
        // itself watches CurrentBooking.json (BridgeFileWatcherService,
        // already built) and brings its own window to front + reloads
        // whenever that file changes - which SetCurrentBooking() above
        // already does on every single click, whether the app was just
        // launched or was already running. No second signal file needed -
        // the app manages its own window, nothing reaches in from
        // outside.
        private void OpenOrRefreshTravelTechUi()
        {
            try
            {
                var alreadyRunning =
                    Process.GetProcessesByName(ProcessName).Length > 0;

                if (alreadyRunning)
                {
                    // CurrentBooking.json was already rewritten above -
                    // the already-running instance's file watcher picks
                    // that up on its own.
                    return;
                }

                var uiExePath = ResolveTravelTechUiExePath();

                if (!File.Exists(uiExePath))
                {
                    Debug.WriteLine(
                        $"TT5: TravelTech.UI.exe not found at {uiExePath}");
                    return;
                }

                Process.Start(uiExePath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("TT5: failed to open/refresh TravelTech.UI - " + ex.Message);
            }
        }
    }
}