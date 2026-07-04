namespace TravelTech.Smartpoint
{
    using Travelport.Smartpoint.Common;
    using Travelport.Smartpoint.Controls.Pnr;
    using Travelport.Smartpoint.Helpers.Core;
    using Travelport.Smartpoint.Helpers.PNR;
    using Travelport.TravelData;
    using TravelTech.Smartpoint.Bootstrap;
    using TravelTech.Smartpoint.Services;

    [SmartPointPlugin(
        Developer = "MSTech Solutions",
        Company = "MSTech Solutions",
        Description = "TravelTech Itinerary 5",
        Version = "1.0.0",
        Build = "12.x")]
    public class Plugin : HostPlugin
    {
        private readonly BookingService _bookingService = new BookingService();

        public override void Execute()
        {
            CoreHelper.Instance.OnSmartpointReady += OnSmartpointReadyHandler;
        }

        private void OnSmartpointReadyHandler(object sender, CoreHelperEventArgs e)
        {
            var bootstrap = new TravelTechBootstrap();
            bootstrap.Initialize();

            PnrHelper.Instance.OnBookingFileDisplayed += OnBookingFileDisplayedHandler;
        }

        private void OnBookingFileDisplayedHandler(object sender, BookingFileDisplayedEventArgs e)
        {
            _bookingService.SetCurrentBooking(e.BookingFile);
        }
    }
}