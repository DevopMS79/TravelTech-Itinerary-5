using System.Diagnostics;
using Travelport.TravelData;

namespace TravelTech.Smartpoint.Services
{
    public class BookingService
    {
        public BookingFile CurrentBooking { get; private set; }

        public void SetCurrentBooking(BookingFile bookingFile)
        {
            CurrentBooking = bookingFile;

            Debug.WriteLine("========== TT5 ==========");
            Debug.WriteLine("Booking Received");

            if (bookingFile != null)
            {
                Debug.WriteLine("Record Locator : " + bookingFile.RecordLocator);
            }

            Debug.WriteLine("BookingFile Type : " + bookingFile.GetType().FullName);
        }
    }
}