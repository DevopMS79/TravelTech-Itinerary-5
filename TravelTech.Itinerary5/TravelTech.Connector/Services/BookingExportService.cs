using System.Text.Json;
using TravelTech.Shared.DTOs;

namespace TravelTech.Connector.Services;

public static class BookingExportService
{
    public static void Export(
        BookingContract contract,
        string outputFolder)
    {
        string file =
            Path.Combine(
                outputFolder,
                $"{contract.PNR}.json");

        string json =
            JsonSerializer.Serialize(
                contract,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

        File.WriteAllText(file, json);
    }
}