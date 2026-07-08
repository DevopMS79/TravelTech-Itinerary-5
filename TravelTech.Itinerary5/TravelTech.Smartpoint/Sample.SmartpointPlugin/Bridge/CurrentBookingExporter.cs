using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

using TravelTech.Smartpoint.Bridge.Models;
using Travelport.TravelData;

namespace TravelTech.Smartpoint.Bridge
{
    public static class CurrentBookingExporter
    {
        private static readonly string Folder =
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "TravelTech",
                "Bridge");

        public static void Export(BookingFile bookingFile)
        {
            Directory.CreateDirectory(Folder);

            string file =
                Path.Combine(
                    Folder,
                    "CurrentBooking.json");

            var document = new BridgeDocument();

            // --------------------------------------------------------
            // Booking
            // --------------------------------------------------------

            document.Booking.PNR = bookingFile.RecordLocator;

            document.Booking.CreatedDate =
                bookingFile.CreationDate.ToString("yyyy-MM-ddTHH:mm:ss");

            // --------------------------------------------------------
            // Passengers
            // --------------------------------------------------------

            foreach (var passenger in bookingFile.Passengers)
            {
                document.Passengers.Add(
                    new BridgePassenger
                    {
                        Title = passenger.Prefix ?? "",
                        FirstName = passenger.FirstName,
                        MiddleName = passenger.MiddleName ?? "",
                        LastName = passenger.LastName,
                        PassengerType = passenger.PassengerType.ToString(),
                        TicketNumber = "",
                        Email = ""
                    });
            }

            var serializer = new JavaScriptSerializer();

            File.WriteAllText(
                file,
                serializer.Serialize(document));

            Debug.WriteLine("TT5 Bridge exported:");
            Debug.WriteLine(file);
        }
    }
}