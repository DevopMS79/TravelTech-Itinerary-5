using System.IO;
using System.Text.Json;
using TravelTech.Core.Converters;

using TravelTech.Core.Bridge.Models;
using TravelTech.Core.Mappers;

using TravelTech.Shared.DTOs;

namespace TravelTech.Core.Services;

public class BridgeImportService
{
    private static readonly string BridgeFile =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TravelTech",
            "Bridge",
            "CurrentBooking.json");

    public BookingContract? Load()
    {
        if (!File.Exists(BridgeFile))
            return null;

        try
        {
            string json = File.ReadAllText(BridgeFile);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            // Add converters that tolerate empty/invalid date strings and common formats
            options.Converters.Add(new NullableDateTimeConverter());
            options.Converters.Add(new DateTimeConverter());

            var document = JsonSerializer.Deserialize<BridgeDocument>(json, options);

            if (document == null)
                return null;

            return BridgeContractMapper.Map(document);
        }
        catch (JsonException ex)
        {
            System.Diagnostics.Debug.WriteLine(
                "TT5 Bridge JSON ERROR:");
            System.Diagnostics.Debug.WriteLine(ex.ToString());

            return null;
        }
        catch (IOException ex)
        {
            System.Diagnostics.Debug.WriteLine(
                "TT5 Bridge IO ERROR:");
            System.Diagnostics.Debug.WriteLine(ex.ToString());

            return null;
        }
    }
}
