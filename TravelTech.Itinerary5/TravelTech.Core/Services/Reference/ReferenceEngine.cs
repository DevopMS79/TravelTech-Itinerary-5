using System.IO;
using System;
using TravelTech.Core.Services;
using TravelTech.Core.Services.Reference.Repositories;

namespace TravelTech.Core.Services.Reference;

public sealed class ReferenceEngine
{
    private readonly AirlineRepository _airlineRepository;

    public ReferenceEngine()
    {
        string databasePath =
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Data",
                "Reference.db");

        _airlineRepository =
            new AirlineRepository(databasePath);
    }

    public string GetAirlineName(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return "";

        ApplicationLogger.Debug(
            "Reference engine airline lookup started.");

        try
        {
            var airlineName = _airlineRepository.GetAirlineName(
                code.Trim().ToUpper());

            ApplicationLogger.Debug(
                "Reference engine airline lookup completed.");

            return airlineName;
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error(
                "Reference engine airline lookup failed.", ex);

            throw;
        }
    }
}

