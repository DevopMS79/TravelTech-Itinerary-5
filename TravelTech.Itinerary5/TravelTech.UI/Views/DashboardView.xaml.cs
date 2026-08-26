using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace TravelTech.UI.Views
{
    /// <summary>
    /// Interaction logic for DashboardView.xaml
    /// </summary>
    public partial class DashboardView : UserControl
    {
        // MainWindow subscribes to this to switch its content, same
        // pattern as BookingsButton_Click etc. - keeps DashboardView from
        // needing to know anything about MainWindow's internal layout.
        public event EventHandler? OpenPnrRequested;

        public DashboardView()
        {
            InitializeComponent();
        }

        private void OpenPnrButton_Click(object sender, RoutedEventArgs e)
        {
            OpenPnrRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}