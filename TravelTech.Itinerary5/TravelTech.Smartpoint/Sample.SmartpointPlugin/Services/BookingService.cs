using System.Collections.Generic;
using System.Diagnostics;
using Travelport.TravelData;
using TravelTech.Smartpoint.Bridge;

namespace TravelTech.Smartpoint.Services
{
    public class BookingService
    {
        private readonly HostCommandService _host = new HostCommandService();

        public BookingFile CurrentBooking { get; private set; }

        public void SetCurrentBooking(BookingFile bookingFile)
        {
            CurrentBooking = bookingFile;

            Debug.WriteLine("========== TT5 ==========");
            Debug.WriteLine($"PNR: {bookingFile.RecordLocator}");
            Debug.WriteLine($"Passengers: {bookingFile.Passengers.Count}");
            Debug.WriteLine($"Segments: {bookingFile.AirSegments.Count}");

            Bridge.CurrentBookingExporter.Export(bookingFile);

            Debug.WriteLine("TT5 Export Complete");
        }

        public IReadOnlyList<string> GetHteLines()
        {
            var lines = _host.Execute("*HTE");

            Debug.WriteLine("======================================");
            Debug.WriteLine("TT5 - RAW *HTE RESPONSE");
            Debug.WriteLine("======================================");

            foreach (var line in lines)
            {
                Debug.WriteLine($"HTE> [{line}]");
            }

            Debug.WriteLine("======================================");

            return lines;
        }

        public IReadOnlyList<string> GetTeLines(string command)
        {
            var lines = _host.Execute(command);

            Debug.WriteLine("======================================");
            Debug.WriteLine($"TT5 - RAW {command} RESPONSE");
            Debug.WriteLine("======================================");

            foreach (var line in lines)
            {
                Debug.WriteLine($"TE> [{line}]");
            }

            Debug.WriteLine("======================================");

            return lines;
        }

        public IReadOnlyList<string> GetHtdLines(string command)
        {
            return GetTeLines(command);
        }

        public IReadOnlyList<string> GetHsrLines(string command)
        {
            return GetTeLines(command);
        }
    }
}        