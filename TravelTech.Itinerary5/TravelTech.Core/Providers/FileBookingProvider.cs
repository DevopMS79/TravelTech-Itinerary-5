using TravelTech.Core.Mappers;
using TravelTech.Core.Services;
using TravelTech.Shared.Models;

namespace TravelTech.Core.Providers;

public class FileBookingProvider : IBookingProvider
{
    private readonly BridgeImportService _bridgeImportService =
        new BridgeImportService();

    public BookingModel? GetBooking(string pnr)
    {
        var contract = _bridgeImportService.Load();

        if (contract == null)
            return null;

        if (!contract.PNR.Equals(
                pnr,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return BookingMapper.Map(contract);
    }
}