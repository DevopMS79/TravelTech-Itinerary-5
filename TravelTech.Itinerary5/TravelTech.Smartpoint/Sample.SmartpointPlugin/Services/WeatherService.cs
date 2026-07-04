namespace Sample.SmartpointPlugin.Services
{
    using System.IO;
    using System.Net;
    using System.Xml.Linq;

    public class WeatherService
    {
        #region Public Methods and Operators

        public XDocument Request(string city)
        {
            XDocument xdoc = null;
            string baseUrl = "http://api.openweathermap.org/data/2.5/forecast/daily?";

            string url = baseUrl + string.Format("q={0}&mode=xml&units=metric&cnt=7&APPID=3b21bddd81be0b22aa687c67fb2d5f2f", city);

            var client = new WebClient();
            Stream data = client.OpenRead(url);
            if (data != null)
            {
                var reader = new StreamReader(data);
                string response = reader.ReadToEnd();
                if (!string.IsNullOrEmpty(response))
                {
                    xdoc = XDocument.Parse(response);
                }
            }

            return xdoc;
        }

        #endregion
    }
}