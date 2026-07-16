using System.Windows.Controls;
using TravelTech.UI.ViewModels.Developer;

namespace TravelTech.UI.Views.Developer;

public partial class ReferenceDataView : UserControl
{
    public ReferenceDataView()
    {
        InitializeComponent();

        var vm = new ReferenceDataViewModel();

        AirlinesGrid.ItemsSource = vm.Airlines;
    }
}