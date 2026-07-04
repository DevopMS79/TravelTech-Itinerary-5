namespace Sample.SmartpointPlugin.Controls
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Media.Imaging;
    using System.Xml.Linq;

    using Sample.SmartpointPlugin.Annotations;
    using Sample.SmartpointPlugin.ViewModels;

    using Travelport.TravelData;

    public sealed class WeatherControl : TabControl, INotifyPropertyChanged
    {
        #region Static Fields

        public static readonly DependencyProperty MockupDataProperty = DependencyProperty.Register(
            "MockupData",
            typeof(bool),
            typeof(WeatherControl),
            new PropertyMetadata(default(bool), PropertyChangedCallback));

        public static readonly DependencyProperty ServiceResponseProperty =
            DependencyProperty.Register(
                "ServiceResponse",
                typeof(List<string>),
                typeof(WeatherControl),
                new PropertyMetadata(default(string), ServiceResponseChanged));

        #endregion

        #region Constructors and Destructors

        public WeatherControl()
        {
            if (this.MockupData)
            {
                this.CreateFakeData();
            }

            this.OnPropertyChanged("WeatherItems");
        }

        #endregion

        #region Public Events

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion

        #region Public Properties

        public bool MockupData
        {
            get
            {
                return (bool)this.GetValue(MockupDataProperty);
            }
            set
            {
                this.SetValue(MockupDataProperty, value);
            }
        }

        public List<string> ServiceResponse
        {
            get
            {
                return (List<string>)this.GetValue(ServiceResponseProperty);
            }
            set
            {
                this.SetValue(ServiceResponseProperty, value);
            }
        }

        #endregion

        #region Methods

        private static void PropertyChangedCallback(
            DependencyObject dependencyObject,
            DependencyPropertyChangedEventArgs dependencyPropertyChangedEventArgs)
        {
            var wc = dependencyObject as WeatherControl;
            wc.CreateFakeData();
        }

        private static void ServiceResponseChanged(
            DependencyObject dependencyObject,
            DependencyPropertyChangedEventArgs dependencyPropertyChangedEventArgs)
        {
            var control = dependencyObject as WeatherControl;
            control.PopulateWithData(dependencyPropertyChangedEventArgs.NewValue as List<string>);
        }

        private void CreateFakeData()
        {
            var vm = this.DataContext as WeatherVM;

            vm.WeatherItems = new ObservableCollection<WeatherItem>();
            for (int i = 1; i <= 5; i++)
            {
                var weatherItem = new WeatherItem();
                weatherItem.Forecast = new List<ForecastItem>();
                weatherItem.IataLocation = new IataLocation("BCN", LocationType.AirportOrCityAirportPreferred);
                for (int c = 1; c <= 7; c++)
                {
                    var forecastItem = new ForecastItem();
                    forecastItem.Date = DateTime.Now.AddDays(c);
                    forecastItem.Description = "sun will shine";
                    forecastItem.Pressure = 1002;
                    forecastItem.PressureUnits = "mb";
                    forecastItem.Temperature = 30.0;
                    forecastItem.TemperatureUnits = "C";
                    forecastItem.Symbol = 800;
                    weatherItem.Forecast.Add(forecastItem);
                    {
                    }
                }

                vm.WeatherItems.Add(weatherItem);
            }

            this.RefreshControl();
        }

        [NotifyPropertyChangedInvocator]
        private void OnPropertyChanged(string propertyName = null)
        {
            PropertyChangedEventHandler handler = this.PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        public void RefreshControl()
        {
            var vm = this.DataContext as WeatherVM;
            this.Items.Clear();
            foreach (WeatherItem weatherItem in vm.WeatherItems)
            {
                var tabItem = new TabItem();
                tabItem.Header = weatherItem.Header;

                var forecastControl = new ForecastControl();
                forecastControl.DataContext = weatherItem;
                tabItem.Content = forecastControl;

                this.Items.Add(tabItem);
            }
        }

        public void PopulateWithData(List<string> data)
        {
            var vm = this.DataContext as WeatherVM;
            var weatherItems = new ObservableCollection<WeatherItem>();
            foreach (string dataItem in data)
            {
                var weatherItem = new WeatherItem();
                weatherItem.Forecast = new List<ForecastItem>();

                XDocument xdoc = XDocument.Parse(dataItem);

                string location = xdoc.Descendants("location").Descendants("name").FirstOrDefault().Value;
                weatherItem.IataLocation = IataLocation.Search(location, true).FirstOrDefault();

                IEnumerable<XElement> dates = xdoc.Descendants("time");
                foreach (XElement day in dates)
                {
                    var forecastItem = new ForecastItem();
                    forecastItem.Date = DateTime.Parse(day.Attribute("day").Value);
                    string iconID = day.Descendants("symbol").FirstOrDefault().Attribute("var").Value;
                    forecastItem.Description = day.Descendants("clouds").FirstOrDefault().Attribute("value").Value;
                    var image =
                        new BitmapImage(new Uri(string.Format("http://openweathermap.org/img/w/{0}.png", iconID)));
                    forecastItem.Icon = image;
                    double temperature =
                        double.Parse(
                            day.Descendants("temperature").FirstOrDefault().Attribute("day").Value,
                            CultureInfo.InvariantCulture);
                    string temperatureUnits = "°C";
                    forecastItem.Temperature = temperature;
                    forecastItem.TemperatureUnits = temperatureUnits;

                    weatherItem.Forecast.Add(forecastItem);
                }

                weatherItems.Add(weatherItem);
            }

            vm.WeatherItems = weatherItems;
            this.RefreshControl();
        }

        #endregion
    }
}