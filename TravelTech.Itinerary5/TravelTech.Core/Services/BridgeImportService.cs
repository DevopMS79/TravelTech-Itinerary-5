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

            ApplicationLogger.Debug(
                "Bridge booking JSON file read successfully.");

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            // Add converters that tolerate empty/invalid date strings and common formats
            options.Converters.Add(new NullableDateTimeConverter());
            options.Converters.Add(new DateTimeConverter());

            var document = JsonSerializer.Deserialize<BridgeDocument>(json, options);

            if (document == null)
            {
                ApplicationLogger.Warning(
                    "Bridge booking JSON deserialized to an empty document.");

                return null;
            }

            var booking = BridgeContractMapper.Map(document);

            ApplicationLogger.Information(
                "Bridge booking imported and mapped successfully.");

            return booking;
        }
        catch (JsonException ex)
        {
            ApplicationLogger.Error(
                "Bridge import failed because the booking JSON is invalid.",
                ex);

            return null;
        }
        catch (IOException ex)
        {
            ApplicationLogger.Error(
                "Bridge import failed because of a file access error.",
                ex);

            return null;
        }
    }
}
