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

        // Empty/null pnr means "load whatever's currently exported" - used
        // by the Load PNR button, which doesn't ask for a PNR code, it
        // just loads whatever TT5 most recently wrote from Smartpoint. A
        // specific pnr still gets validated as before (kept for any other
        // caller that might pass one).
        if (!string.IsNullOrWhiteSpace(pnr) &&
            !contract.PNR.Equals(pnr, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return BookingMapper.Map(contract);
    }
}