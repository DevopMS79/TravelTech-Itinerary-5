using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Travelport.TravelData;
using TravelTech.Smartpoint.Bridge.Mappers;
using TravelTech.Smartpoint.Bridge.Models;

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

            var document =
                BridgeMapper.Map(bookingFile);

            var serializer =
                new JavaScriptSerializer();

            File.WriteAllText(
                file,
                serializer.Serialize(document));

            Debug.WriteLine("TT5 Bridge exported:");
            Debug.WriteLine(file);
        }
    }
}