using System.Text.Json;
using TravelTech.Core.Mappers;
using TravelTech.Core.Services;
using TravelTech.Shared.DTOs;
using TravelTech.Shared.Models;

namespace TravelTech.Core.Providers;

public class FileBookingProvider : IBookingProvider
{
    public BookingModel? GetBooking(string pnr)
    {
        string file =
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Inbox",
                $"{pnr}.json");

        if (!File.Exists(file))
            return null;

        string json =
            File.ReadAllText(file);

        var contract =
            JsonSerializer.Deserialize<BookingContract>(json);

        if (contract == null)
            return null;

        return BookingMapper.Map(contract);
    }
}