using System;
using System.Linq;
using TravelTech.Smartpoint.ReferenceData;
using Travelport.TravelData.Cache;

namespace TravelTech.Smartpoint.Services
{
    internal sealed class ReferenceProvider
    {
        private readonly CacheDataset _cache;

        public ReferenceProvider()
        {
            _cache = new CacheDataset();
        }

        public AirportInfo GetAirport(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            code = code.Trim().ToUpperInvariant();

            var matches = _cache.Location
                                .Where(l => l.Code == code)
                                .ToList();

            if (!matches.Any())
                return null;

            var airport = matches.FirstOrDefault(l => l.IsAirport);

            if (airport == null)
                airport = matches.First();

            return new AirportInfo
            {
                Code = airport.Code,
                AirportName = airport.Name,
                CityCode = airport.CityCode,
                CityName = airport.CityName,
                CountryCode = airport.CountryCode,
                CountryName = airport.CountryName,
                IsAirport = airport.IsAirport
            };
        }

        //public AircraftInfo GetAircraft(string code)
        //{
        //    if (string.IsNullOrWhiteSpace(code))
        //        return null;
        //
        //    code = code.Trim().ToUpperInvariant();
        //
        //    var equipment = _cache.EquipmentType
        //                          .FirstOrDefault(e => e.Code == code);
        //
        //    if (equipment == null)
        //        return null;
        //
        //    // TEMP: discover EquipmentTypeRow properties
        //    foreach (var prop in equipment.GetType().GetProperties())
        //    {
        //        System.Diagnostics.Debug.WriteLine($"{prop.Name} = {prop.GetValue(equipment, null)}");
        //    }
        //
        //    return new AircraftInfo
        //    {
        //        Code = equipment.Code,
        //        Name = equipment.Code // temporary
        //    };
        //}

        public AircraftInfo GetAircraft(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            code = code.Trim().ToUpperInvariant();

            var equipment = _cache.EquipmentType
                                  .FirstOrDefault(e => e.Code == code);

            if (equipment == null)
                return null;

            return new AircraftInfo
            {
                Code = equipment.Code,
                Name = equipment.ShortName
            };
        }
    }
}