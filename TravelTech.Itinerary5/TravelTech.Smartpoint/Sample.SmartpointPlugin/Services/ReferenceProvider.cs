using System;
using System.Linq;
using TravelTech.Smartpoint.ReferenceData;
using Travelport.TravelData.Cache;


namespace TravelTech.Smartpoint.Services
{
    internal sealed class ReferenceProvider
    {
        private readonly CacheDataset _cache;

        // TEMP DIAGNOSTIC
        //public int EquipmentTypeCacheCount => _cache.EquipmentType.Count();

        public ReferenceProvider()
        {
            _cache = new CacheDataset();

            //var logPath = System.IO.Path.Combine(
            //    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            //    "TravelTech",
            //    "Logs",
            //    "ReferenceProvider-test.log");
            //
            //System.IO.File.AppendAllText(
            //    logPath,
            //    "\r\nAIRLINE LOOKUP TEST: " +
            //    (GetCarrierName("MS") ?? "NOT FOUND") +
            //    "\r\n");
        }

        public string GetCarrierName(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            code = code.Trim().ToUpperInvariant();

            var carrier = _cache.Carrier.FirstOrDefault(
                c => c.Code == code);

            if (carrier == null)
                return null;

            return !string.IsNullOrWhiteSpace(carrier.Name)
                ? carrier.Name
                : carrier.ShortName;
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

        // Fare-class-to-cabin mapping is airline-specific (e.g. "T" can be
        // Economy on one carrier and something else on another), so this table
        // is keyed by both the booking class code and the carrier - not just
        // the code alone.
        public string GetCabinClassName(string carrierCode, string bookingClassCode)
        {
            if (string.IsNullOrWhiteSpace(bookingClassCode))
                return null;

            bookingClassCode = bookingClassCode.Trim().ToUpperInvariant();

            var match = _cache.CabinClass.FirstOrDefault(c =>
                c.Code == bookingClassCode &&
                (string.IsNullOrWhiteSpace(carrierCode) ||
                 string.Equals(
                     c.AirlineCode, carrierCode,
                     StringComparison.OrdinalIgnoreCase)));

            // Fall back to a carrier-agnostic match if nothing was found for this
            // specific airline - some tables carry a generic/blank AirlineCode
            // row as a default.
            if (match == null)
            {
                match = _cache.CabinClass.FirstOrDefault(c =>
                    c.Code == bookingClassCode);
            }

            return match?.Description;
        }
    }
}