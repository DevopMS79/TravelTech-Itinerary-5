using System.Diagnostics;
using Travelport.TravelData;

namespace TravelTech.Smartpoint.Services
{
    public class BookingService
    {
        public BookingFile CurrentBooking { get; private set; }

        public bool HasBooking => CurrentBooking != null;

        public void SetCurrentBooking(BookingFile bookingFile)
        {
            CurrentBooking = bookingFile;

            Debug.WriteLine("====================================");
            Debug.WriteLine("TravelTech Itinerary 5");
            Debug.WriteLine("Booking received from Smartpoint");

            if (bookingFile == null)
            {
                Debug.WriteLine("BookingFile : NULL");
                return;
            }

            Debug.WriteLine($"Booking Type : {bookingFile.GetType().FullName}");
        }

        public void Clear()
        {
            CurrentBooking = null;
        }
    }
}