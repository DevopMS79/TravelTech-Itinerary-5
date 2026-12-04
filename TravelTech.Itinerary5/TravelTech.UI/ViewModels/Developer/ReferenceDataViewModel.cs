using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using TravelTech.Core.Services.Reference.Repositories;
using TravelTech.Shared.Models.Reference;
using TravelTech.Core.Services;


namespace TravelTech.UI.ViewModels.Developer;

public class ReferenceDataViewModel
{
    public List<AirlineReferenceModel> Airlines { get; }

    public ReferenceDataViewModel()
    {
        string databasePath =
            Path.Combine(
                TravelTech.Core.Services.ApplicationFolderService.BasePath,
                "Data",
                "Reference.db");

        var repository =
            new AirlineRepository(databasePath);

        ApplicationLogger.Debug(
            "Reference data view model loading started.");

        Airlines = repository.GetAirlines();

        ApplicationLogger.Information(
            $"Reference data view model loaded. Airline count: {Airlines.Count}.");
    }
}