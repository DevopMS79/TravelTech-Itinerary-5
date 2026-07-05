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

            Debug.WriteLine("==================================");
            Debug.WriteLine("TT5 Booking Received");

            if (bookingFile == null)
            {
                Debug.WriteLine("BookingFile = NULL");
                return;
            }

            Debug.WriteLine("BookingFile Type : " + bookingFile.GetType().FullName);
        }
    }
}