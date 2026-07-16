using System;
using System.IO;
using System.Windows;
using TravelTech.Core.Services.Reference.Repositories;
using TravelTech.Core.Services;

namespace TravelTech.UI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplicationFolderService.Initialize();

        string databasePath =
            Path.Combine(
                ApplicationFolderService.BasePath,
                "Data",
                "Reference.db");

        var repository =
            new AirlineRepository(databasePath);

        repository.Initialize();
    }
}