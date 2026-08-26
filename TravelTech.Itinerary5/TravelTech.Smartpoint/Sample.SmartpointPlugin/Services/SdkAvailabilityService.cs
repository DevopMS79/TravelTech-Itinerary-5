using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Travelport.Smartpoint.Helpers.UI;
using Travelport.TravelData;
using Travelport.TravelData.Factory;
using Travelport.TravelData.Search;

namespace TravelTech.Smartpoint.Services
{
    // Looks up a live AirSegment (carrying equipment/aircraft data) for a
    // specific flight via GalileoFactory.GetAvailability. Unlike the plain
    // PNR retrieval used everywhere else in this plugin, an availability
    // search actually returns equipment type - confirmed via the SDK docs
    // (AirAvailabilityResponse.Segments is a ReadOnlyCollection<AirSegment>,
    // same type as everywhere else, so it slots straight into the existing
    // ReferenceProvider.GetAircraft(...) cache lookup with no new parsing).
    //
    // GetAvailability is declared on GalileoFactory (the base class
    // GalileoDesktopFactory implements), and its documented exceptions
    // (DesktopNotStartedException, DesktopUserNotSignedOnException) confirm
    // it has its own Desktop-session implementation - so this rides on the
    // same already-authenticated terminal session as SdkTicketRetrievalService,
    // not a separate UniversalAPI connection.
    internal sealed class SdkAvailabilityService
    {
        private const bool EnableSdkDiagnostics = true;

        // Cache per flight+date+route so repeated coupons for the same
        // physical flight (e.g. a conjunction ticket's own coupon plus the
        // reissued ticket's matching coupon) don't trigger duplicate host
        // round-trips.
        private static readonly Dictionary<string, AirSegment> _cache =
            new Dictionary<string, AirSegment>();

        public AirSegment GetAvailabilitySegment(
            AirVendor carrier,
            string flightNumber,
            string originCode,
            string destinationCode,
            DateTime departureDate)
        {
            string carrierCode = carrier.Code ?? carrier.ToString();

            if (string.IsNullOrWhiteSpace(carrierCode) ||
                string.IsNullOrWhiteSpace(flightNumber) ||
                string.IsNullOrWhiteSpace(originCode) ||
                string.IsNullOrWhiteSpace(destinationCode))
            {
                return null;
            }

            string cacheKey =
                $"{carrierCode}{flightNumber}-{originCode}{destinationCode}-{departureDate:yyyyMMdd}";

            AirSegment cached;

            if (_cache.TryGetValue(cacheKey, out cached))
            {
                Debug.WriteLine("AVAILABILITY CACHE HIT : " + cacheKey);
                return cached;
            }

            var te = UIHelper.Instance.CurrentTEControl;

            if (te?.Connection?.CommunicationFactory == null)
                return null;

            var factory =
                te.Connection.CommunicationFactory as GalileoDesktopFactory;

            if (factory == null)
                return null;

            int parsedFlightNumber;

            if (!int.TryParse(flightNumber, out parsedFlightNumber))
                return null;

            var search = new AirAvailabilitySearch(
                originCode, destinationCode, departureDate)
            {
                NumberOfPassengers = 1,
                ClassOfService = ClassOfService.Economy,
                WidenSearch = true,
                AllowSimilarClass = true
            };

            // Search across common cabin class codes, rather than being limited
            // to Economy only.
            foreach (var classCode in new[] { 'Y', 'J', 'C', 'F' })
            {
                search.SpecificClasses.Add(classCode);
            }



            Debug.WriteLine("================================");
            Debug.WriteLine("AVAILABILITY SDK REQUEST");
            Debug.WriteLine(
                $"Carrier={carrierCode} Flight={flightNumber} " +
                $"{originCode}-{destinationCode} Date={departureDate:yyyy-MM-dd}");
            Debug.WriteLine("================================");

            AirAvailabilityResponse response;

            try
            {
                response = factory.GetAvailability(search);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "AVAILABILITY SDK CALL FAILED: " + ex.GetType().Name +
                    " - " + ex.Message);
                return null;
            }

            var matched = response?.Segments?.FirstOrDefault(s =>
                string.Equals(
                    s.Carrier?.Code ?? s.Carrier?.ToString(), carrierCode,
                    StringComparison.OrdinalIgnoreCase) &&
                string.Equals(
                    s.FlightNumber.ToString(), flightNumber,
                    StringComparison.OrdinalIgnoreCase));

            // Fallback: the ticketed marketing flight number sometimes
            // doesn't appear as its own entry in the availability
            // response at all (confirmed via a real PNR - SV389 never
            // showed up in 16 results for that exact route/date). But
            // several of the returned flights carry their own
            // CodeshareInfo/OperatingCarrier data (confirmed in the raw
            // response XML, e.g. an MH-marketed flight explicitly showing
            // "OperatingCarrier: SAUDI ARABIAN AIRLINES" with an
            // operating flight number). Scan the same already-fetched
            // response for any entry whose OWN operating-carrier/flight
            // matches what we searched for - no second host call needed,
            // just checking data we already received.
            if (matched == null && response?.Segments != null)
            {
                var codeshareMatch = response.Segments.FirstOrDefault(s =>
                    s.CodeshareInfo?.OperatingCarrier != null &&
                    string.Equals(
                        s.CodeshareInfo.OperatingCarrier.Code
                            ?? s.CodeshareInfo.OperatingCarrier.ToString(),
                        carrierCode,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        s.CodeshareInfo.OperatingFlightNumber,
                        flightNumber,
                        StringComparison.OrdinalIgnoreCase));

                if (codeshareMatch != null)
                {
                    matched = codeshareMatch;

                    Debug.WriteLine(
                        $"AVAILABILITY: matched {carrierCode}{flightNumber} via " +
                        $"CodeshareInfo on a different marketing entry " +
                        $"({codeshareMatch.Carrier}{codeshareMatch.FlightNumber})");
                }
            }

            if (matched != null)
            {
                _cache[cacheKey] = matched;

                if (EnableSdkDiagnostics)
                {
                    Debug.WriteLine(
                        "AVAILABILITY MATCH: EquipmentType=[" +
                        (matched.EquipmentType.ToString() ?? "NULL") + "]");
                }
            }
            else if (EnableSdkDiagnostics)
            {
                Debug.WriteLine(
                    "AVAILABILITY: no matching segment in response for " +
                    cacheKey +
                    " (ResponseSegmentCount=" +
                    (response?.Segments?.Count.ToString() ?? "NULL response") +
                    ")");
            }

            return matched;
        }

        public static void ClearCache()
        {
            _cache.Clear();
        }
    }
}