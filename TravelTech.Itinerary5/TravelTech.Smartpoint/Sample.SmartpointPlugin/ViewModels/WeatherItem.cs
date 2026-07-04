namespace Sample.SmartpointPlugin.ViewModels
{
    using System.Collections.Generic;

    using Travelport.TravelData;

    public class WeatherItem
    {
        #region Public Properties

        public List<ForecastItem> Forecast { get; set; }

        public string Header
        {
            get
            {
                return this.IataLocation.CityCode;
            }
        }

        public IataLocation IataLocation { get; set; }

        #endregion
    }
}