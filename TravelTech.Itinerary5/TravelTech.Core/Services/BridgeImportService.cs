using System.IO;
using System.Text.Json;

using TravelTech.Core.Bridge.Models;
using TravelTech.Core.Mappers;

using TravelTech.Shared.DTOs;

namespace TravelTech.Core.Services;

public class BridgeImportService
{
    public BookingContract? Load(string file)
    {
        if (!File.Exists(file))
            return null;

        string json = File.ReadAllText(file);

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