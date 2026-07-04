namespace Sample.SmartpointPlugin.ViewModels
{
    using System;
    using System.Windows.Media.Imaging;

    public class ForecastItem
    {
        /* <time day="2013-09-19">
      <symbol number="800" name="sky is clear" var="02d"/>
      <precipitation/>
      <windDirection deg="141" code="SE" name="SouthEast"/>
      <windSpeed mps="2.65" name="Light breeze"/>
      <temperature day="24.79" min="23.06" max="25.14" night="23.06" eve="24.16" morn="24"/>
      <pressure unit="hPa" value="1019.1"/>
      <humidity value="89" unit="%"/>
      <clouds value="sky is clear" all="8" unit="%"/>
    </time>*/

        #region Public Properties

        public DateTime Date { get; set; }
        public string Description { get; set; }

        public string DisplayableDate
        {
            get
            {
                return this.Date.DayOfWeek.ToString();
            }
        }

        public BitmapImage Icon { get; set; }
        public double Pressure { get; set; }
        public string PressureUnits { get; set; }

        public int Symbol { get; set; }

        public double Temperature { get; set; }

        public string TemperatureUnits { get; set; }

        #endregion
    }
}