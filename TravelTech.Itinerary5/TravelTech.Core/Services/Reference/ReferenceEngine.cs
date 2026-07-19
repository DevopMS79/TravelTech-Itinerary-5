using System.IO;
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

        return _airlineRepository.GetAirlineName(
            code.Trim().ToUpper());
    }
}

