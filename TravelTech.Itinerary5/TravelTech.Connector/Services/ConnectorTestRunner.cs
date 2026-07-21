using System;
using System.IO;
using TravelTech.Connector.Providers;
using TravelTech.Connector.SampleData;
using TravelTech.Core.Services;

namespace TravelTech.Connector.Services;

public static class ConnectorTestRunner
{
    public static void RunSample()
    {
        var booking =
            SampleBookingContractFactory.Create();

        BookingExportService.Export(
            booking,
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Inbox"));
    }

    public static void RunLive(string pnr)
    {
        var provider = new TravelportBookingProvider();
                
        var bookingFile = provider.GetBooking(pnr);

        if (bookingFile == null)
            throw new Exception($"PNR '{pnr}' not found.");

        var adapter = new SmartpointAdapter();

        var booking = adapter.Convert(bookingFile);

        BookingExportService.Export(
            booking,
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Inbox"));
    }
}