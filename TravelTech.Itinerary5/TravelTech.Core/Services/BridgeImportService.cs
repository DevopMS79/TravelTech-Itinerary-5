using System.IO;
using System.Text.Json;

using TravelTech.Core.Bridge.Models;
using TravelTech.Core.Mappers;

using TravelTech.Shared.DTOs;

namespace TravelTech.Core.Services;

public class BridgeImportService
{
    private static readonly string BridgeFile =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "TravelTech",
            "Bridge",
            "CurrentBooking.json");

    public BookingContract? Load()
    {
        if (!File.Exists(BridgeFile))
            return null;

        string json = File.ReadAllText(BridgeFile);

        var document =
            JsonSerializer.Deserialize<BridgeDocument>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        if (document == null)
            return null;

        return BridgeContractMapper.Map(document);
    }
}