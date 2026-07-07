using System.Diagnostics;
using Travelport.TravelData;
using TravelTech.Smartpoint.Bridge;

namespace TravelTech.Smartpoint.Services
{
    public class BookingService
    {
        public BookingFile CurrentBooking { get; private set; }

        public void SetCurrentBooking(BookingFile bookingFile)
        {
            CurrentBooking = bookingFile;
            Debug.WriteLine("TT5 EXPORT STARTED");
            CurrentBookingExporter.Export(bookingFile);
            Debug.WriteLine("TT5 EXPORT FINISHED");

            Debug.WriteLine("========== TT5 ==========");
            Debug.WriteLine("========== PASSENGERS ==========");

            foreach (var passenger in bookingFile.Passengers)
            {
                Debug.WriteLine(passenger.GetType().FullName);

                foreach (var prop in passenger.GetType().GetProperties())
                {
                    try
                    {
                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(passenger)}");
                    }
                    catch
                    {
                    }
                }

                Debug.WriteLine("--------------------------------");
            }
        }
    }
}