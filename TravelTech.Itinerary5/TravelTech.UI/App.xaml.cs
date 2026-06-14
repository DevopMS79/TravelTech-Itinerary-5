using System.Windows;
using TravelTech.Core.Services;

namespace TravelTech.UI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplicationFolderService.Initialize();
    }
}