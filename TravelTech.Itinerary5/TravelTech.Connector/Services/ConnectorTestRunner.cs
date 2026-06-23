using TravelTech.Connector.SampleData;
using TravelTech.Core.Services;

namespace TravelTech.Connector.Services;

public static class ConnectorTestRunner
{
    public static void Run()
    {
        var booking =
            SampleBookingContractFactory.Create();

        BookingExportService.Export(
            booking,
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Inbox"));
    }
}