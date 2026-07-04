namespace Sample.SmartpointPlugin.ViewModels
{
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Linq;
    using System.Windows.Input;

    using Sample.SmartpointPlugin.Services;

    using Travelport.MvvmHelper;
    using Travelport.MvvmHelper.ViewModels;
    using Travelport.Smartpoint.Helpers.PNR;
    using Travelport.TravelData;

    public class WeatherVM : ViewModelBase
    {
        #region Fields

        private BookingFile oldBf = null;

        private RelayCommand openCommand;

        private List<string> serviceResponse;

        #endregion

        #region Public Properties

        public ICommand OpenCommand
        {
            get
            {
                return this.openCommand ?? (this.openCommand = new RelayCommand(a => this.Open()));
            }
        }

        public List<string> ServiceResponse
        {
            get
            {
                return this.serviceResponse;
            }
            set
            {
                this.serviceResponse = value;
                this.OnPropertyChanged("ServiceResponse");
            }
        }

        public ObservableCollection<WeatherItem> WeatherItems { get; set; }

        #endregion

        #region Methods

        public string CallService(string city)
        {
            var service = new WeatherService();
            return service.Request(city).ToString();
        }

        private void Open()
        {
            if (this.oldBf == null
                || (this.oldBf != null & this.oldBf != PnrHelper.Instance.CurrentPnrViewerControl.BookingFile))
            {
                // gets all the segments and call the weather service
                var response = new List<string>();
                BookingFile bf = PnrHelper.Instance.CurrentPnrViewerControl.BookingFile;
                if (bf.AirSegments.Any())
                {
                    bf.AirSegments.ToList().ForEach(p => response.Add(this.CallService(p.Destination.CityName)));
                }

                this.ServiceResponse = response;
            }
        }

        #endregion
    }
}