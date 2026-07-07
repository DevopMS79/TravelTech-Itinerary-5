using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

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
                    "CurrentBooking.txt");

            using (var writer = new StreamWriter(file, false))
            {
                writer.WriteLine("PNR=" + bookingFile.RecordLocator);
                writer.WriteLine("Created=" + bookingFile.CreationDate);

                foreach (var passenger in bookingFile.Passengers)
                {
                    writer.WriteLine(
                        $"PAX={passenger.FirstName}|{passenger.LastName}|{passenger.PassengerType}");
                }
            }

            Debug.WriteLine("TT5 Bridge exported:");
            Debug.WriteLine(file);
        }
    }
}