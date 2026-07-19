using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Smartpoint.ReferenceData
{
    internal sealed class AirportInfo
    {
        public string Code { get; set; }

        public string AirportName { get; set; }

        public string CityCode { get; set; }

        public string CityName { get; set; }

        public string CountryCode { get; set; }

        public string CountryName { get; set; }

        public bool IsAirport { get; set; }
    }
}