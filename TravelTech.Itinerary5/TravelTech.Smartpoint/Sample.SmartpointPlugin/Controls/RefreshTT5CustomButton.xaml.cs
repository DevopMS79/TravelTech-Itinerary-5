namespace Sample.SmartpointPlugin.Controls
{
    using Sample.SmartpointPlugin.ViewModels;

    public partial class RefreshTT5CustomButton
    {
        public RefreshTT5CustomButton()
        {
            InitializeComponent();

            var vm = new RefreshTT5VM();
            DataContext = vm;
            Command = vm.RefreshCommand;
        }
    }
}