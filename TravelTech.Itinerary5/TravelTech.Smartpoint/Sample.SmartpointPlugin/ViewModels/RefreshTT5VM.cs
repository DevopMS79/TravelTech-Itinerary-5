namespace Sample.SmartpointPlugin.ViewModels
{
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
        }
    }
}