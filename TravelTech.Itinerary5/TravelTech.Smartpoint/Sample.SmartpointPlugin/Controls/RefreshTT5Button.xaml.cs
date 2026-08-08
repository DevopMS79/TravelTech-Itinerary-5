namespace Sample.SmartpointPlugin.Controls
{
    using Sample.SmartpointPlugin.ViewModels;

    public partial class RefreshTT5Button
    {
        public RefreshTT5Button()
        {
            InitializeComponent();

            var vm = new RefreshTT5VM();
            DataContext = vm;
            Command = vm.RefreshCommand;
        }
    }
}