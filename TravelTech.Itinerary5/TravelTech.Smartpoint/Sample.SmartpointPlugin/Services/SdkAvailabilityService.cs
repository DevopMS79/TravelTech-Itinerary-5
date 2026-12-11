using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
                Log("AVAILABILITY CACHE HIT : " + cacheKey);
                return cached;
            }

            Log("AVAILABILITY LOOKUP START: " + cacheKey);

            var te = UIHelper.Instance.CurrentTEControl;

            if (te?.Connection?.CommunicationFactory == null)
            {
                Log("AVAILABILITY: no terminal connection/factory - skipped");
                return null;
            }

            var factory =
                te.Connection.CommunicationFactory as GalileoDesktopFactory;

            if (factory == null)
            {
                Log("AVAILABILITY: factory is not a GalileoDesktopFactory - skipped");
                return null;
            }

            int parsedFlightNumber;

            if (!int.TryParse(flightNumber, out parsedFlightNumber))
                return null;

            var response = RunSearch(
                factory, BuildSearch(originCode, destinationCode, departureDate),
                carrierCode, flightNumber, originCode, destinationCode,
                departureDate, "SEARCH");

            var matched = FindMatch(response, carrierCode, flightNumber);

            if (matched != null)
            {
                _cache[cacheKey] = matched;

                if (EnableSdkDiagnostics)
                {
                    Log(
                        "AVAILABILITY MATCH: EquipmentType=[" +
                        (matched.EquipmentType.ToString() ?? "NULL") + "]");

                    // TERMINAL DIAGNOSTIC - shows every place the SDK could
                    // carry a terminal for the matched flight.
                    Log(
                        "TERMINAL DIAG " + cacheKey +
                        ": OriginTerminal=[" + (matched.OriginTerminal ?? "NULL") + "]" +
                        " DestinationTerminal=[" + (matched.DestinationTerminal ?? "NULL") + "]" +
                        " Legs=" + (matched.Legs?.Count.ToString() ?? "NULL") +
                        " FlightDetailInfos=" + (matched.FlightDetailInfos?.Count.ToString() ?? "NULL"));

                    if (matched.Legs != null)
                    {
                        foreach (var leg in matched.Legs)
                        {
                            Log(
                                "TERMINAL DIAG leg " + leg.Origin + "-" + leg.Destination +
                                ": OriginTerminal=[" + (leg.OriginTerminal ?? "NULL") + "]" +
                                " DestinationTerminal=[" + (leg.DestinationTerminal ?? "NULL") + "]");
                        }
                    }

                    if (matched.FlightDetailInfos != null)
                    {
                        foreach (var fdi in matched.FlightDetailInfos)
                        {
                            Log(
                                "TERMINAL DIAG detail " + fdi.OriginCityOrAirportCode + "-" +
                                fdi.DestinationCityOrAirportCode +
                                ": OriginTerminal=[" + (fdi.OriginTerminal ?? "NULL") + "]" +
                                " DestinationTerminal=[" + (fdi.DestinationTerminal ?? "NULL") + "]");
                        }
                    }
                }
            }
            else if (EnableSdkDiagnostics)
            {
                if (response?.Segments != null)
                {
                    foreach (var s in response.Segments.Take(30))
                    {
                        Log(
                            "AVAILABILITY LISTED: " + s.Carrier + s.FlightNumber +
                            " " + s.Origin + "-" + s.Destination +
                            " " + s.StartDateTime.ToString("HH:mm") +
                            " OriginTerminal=[" + (s.OriginTerminal ?? "NULL") + "]");
                    }
                }

                Log(
                    "AVAILABILITY: no matching segment in response for " +
                    cacheKey +
                    " (ResponseSegmentCount=" +
                    (response?.Segments?.Count.ToString() ?? "NULL response") +
                    ")");
            }

            return matched;
        }

        // ------------------------------------------------------------
        // Fallback: the host's own flight-detail entry (TTB<segment>), the
        // same entry Smartpoint sends when you click a flight number.
        //
        // Only used when the availability search could not find the flight
        // (it only returns the first ~15 flights for a route, so busy routes
        // can miss one) AND no terminal is known from any other source.
        // Results - including "nothing found" - are cached per flight/date,
        // so each flight costs at most one host entry per Smartpoint session.
        // ------------------------------------------------------------

        internal sealed class HostFlightInfo
        {
            public string OriginTerminal = "";
            public string DestinationTerminal = "";
            public string Equipment = "";
        }

        private static readonly Dictionary<string, HostFlightInfo> _ttbCache =
            new Dictionary<string, HostFlightInfo>();

        private static readonly HashSet<string> _noTerminalAirports =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public HostFlightInfo GetFlightInfoFromHost(
            string carrierCode,
            string flightNumber,
            int segmentNumber,
            string originCode,
            string destinationCode,
            DateTime departureDate,
            bool needDeparture,
            bool needArrival)
        {
            if (segmentNumber <= 0 ||
                string.IsNullOrWhiteSpace(carrierCode) ||
                string.IsNullOrWhiteSpace(flightNumber) ||
                string.IsNullOrWhiteSpace(originCode) ||
                string.IsNullOrWhiteSpace(destinationCode))
            {
                return null;
            }

            string key =
                $"{carrierCode}{flightNumber}-{originCode}{destinationCode}-{departureDate:yyyyMMdd}";

            HostFlightInfo cached;

            if (_ttbCache.TryGetValue(key, out cached))
            {
                Log("TTB CACHE HIT : " + key);
                return cached;
            }

            // Airports where the host has already answered "no terminal" are
            // not asked again (e.g. Doha has no terminals), so they never add
            // a host entry to later PNRs.
            bool askForDeparture = needDeparture && !_noTerminalAirports.Contains(originCode);
            bool askForArrival = needArrival && !_noTerminalAirports.Contains(destinationCode);

            if (!askForDeparture && !askForArrival)
            {
                Log("TTB SKIPPED (airport known to have no terminal): " + key);
                return null;
            }

            var te = UIHelper.Instance.CurrentTEControl;

            if (te?.Connection?.CommunicationFactory == null)
                return null;

            string command = "TTB" + segmentNumber;

            Log("TTB ENTRY SENT: " + command + " for " + key);

            IEnumerable<string> lines;

            try
            {
                lines = te.Connection.CommunicationFactory.SendTerminalCommand(command);
            }
            catch (Exception ex)
            {
                Log("TTB ENTRY FAILED: " + ex.GetType().Name + " - " + ex.Message);
                return null;
            }

            if (lines == null)
                return null;

            var text = string.Join("\n", lines);

            foreach (var line in text.Split('\n').Take(25))
                Log("TTB REPLY: " + line);

            // Safety: only accept the reply if it is really about this flight
            // and date (title line e.g. " QR 1083  MONDAY  14 DEC 26"), so a
            // wrong segment number or an error screen can never put a wrong
            // terminal on a ticket.
            string dateText = departureDate
                .ToString("dd MMM yy", System.Globalization.CultureInfo.InvariantCulture)
                .ToUpperInvariant();

            bool headerOk =
                Regex.IsMatch(
                    text,
                    @"\b" + Regex.Escape(carrierCode) + @"\s*" +
                    Regex.Escape(flightNumber) + @"\b",
                    RegexOptions.IgnoreCase) &&
                text.IndexOf(dateText, StringComparison.OrdinalIgnoreCase) >= 0;

            if (!headerOk)
            {
                Log("TTB REPLY did not match " + key + " - ignored");
                _ttbCache[key] = null;
                return null;
            }

            // The reply is a small table, e.g.
            //  BRD TIME    T D/I  OFF TIME    T D/I   FLY/GROUND      EQP   E
            //  KWI 2220    4  I   DOH 2345       I    1:25            77W   E
            // T = terminal (blank when the airport has none), EQP = aircraft.
            var info = new HostFlightInfo();
            bool rowFound = false;

            foreach (Match row in Regex.Matches(
                text,
                @"^\s*([A-Z]{3})\s+(\d{4})\s+(?:(\S+)\s+)?([DI])\s+([A-Z]{3})\s+(\d{4})\s+(?:(\S+)\s+)?([DI])\s+\d+:\d{2}(?:\s+\d+:\d{2})?\s+([A-Z0-9]{3})\b",
                RegexOptions.Multiline))
            {
                if (!string.Equals(row.Groups[1].Value, originCode, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(row.Groups[5].Value, destinationCode, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                info.OriginTerminal = row.Groups[3].Success ? row.Groups[3].Value : "";
                info.DestinationTerminal = row.Groups[7].Success ? row.Groups[7].Value : "";
                info.Equipment = row.Groups[9].Value;
                rowFound = true;
                break;
            }

            // Older/alternate wording: "DEPARTS KWI TERMINAL 4".
            if (!rowFound)
            {
                var dep = Regex.Match(
                    text,
                    @"DEPARTS\s+" + Regex.Escape(originCode) + @"\s+TERMINAL\s+(\S+)",
                    RegexOptions.IgnoreCase);

                if (dep.Success)
                    info.OriginTerminal = dep.Groups[1].Value;

                var arr = Regex.Match(
                    text,
                    @"ARRIVES\s+" + Regex.Escape(destinationCode) + @"\s+TERMINAL\s+(\S+)",
                    RegexOptions.IgnoreCase);

                if (arr.Success)
                    info.DestinationTerminal = arr.Groups[1].Value;
            }

            Log("TTB PARSED: Equipment=[" + info.Equipment +
                "] DepartTerminal=[" + info.OriginTerminal +
                "] ArriveTerminal=[" + info.DestinationTerminal + "]");

            // Remember airports for which the host gave no terminal, so they are
            // not looked up again this session.
            if (rowFound)
            {
                if (needDeparture && string.IsNullOrWhiteSpace(info.OriginTerminal))
                    _noTerminalAirports.Add(originCode);

                if (needArrival && string.IsNullOrWhiteSpace(info.DestinationTerminal))
                    _noTerminalAirports.Add(destinationCode);
            }

            _ttbCache[key] = info;

            return info;
        }

        // Writes to the Visual Studio Output window AND to a log file, so the
        // lines can be read without a debugger attached:
        //   %AppData%\TravelTech\Logs\availability.log
        private static readonly object _logLock = new object();

        // The file log is written only when "Enable Diagnostic Logging" is
        // ticked in TT5 Settings > General. That setting is stored in
        // %AppData%\TravelTech\Settings\settings.json; it is re-read only when
        // the file changes, so this costs one cheap timestamp check per call.
        private static DateTime _settingsStamp = DateTime.MinValue;
        private static bool _fileLoggingOn;

        private static bool FileLoggingEnabled()
        {
            try
            {
                var settingsPath = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.ApplicationData),
                    "TravelTech", "Settings", "settings.json");

                var info = new FileInfo(settingsPath);

                if (!info.Exists)
                    return false;

                if (info.LastWriteTimeUtc != _settingsStamp)
                {
                    var json = File.ReadAllText(settingsPath);

                    _fileLoggingOn = Regex.IsMatch(
                        json,
                        "\"EnableDiagnosticLogging\"\\s*:\\s*true",
                        RegexOptions.IgnoreCase);

                    _settingsStamp = info.LastWriteTimeUtc;
                }

                return _fileLoggingOn;
            }
            catch
            {
                return false;
            }
        }

        private static void Log(string message)
        {
            Debug.WriteLine(message);

            if (!FileLoggingEnabled())
                return;

            try
            {
                lock (_logLock)
                {
                    var dir = Path.Combine(
                        Environment.GetFolderPath(
                            Environment.SpecialFolder.ApplicationData),
                        "TravelTech", "Logs");

                    Directory.CreateDirectory(dir);

                    var path = Path.Combine(dir, "availability.log");

                    // Keep the file small: start over once it passes ~1 MB.
                    var info = new FileInfo(path);
                    if (info.Exists && info.Length > 1024 * 1024)
                        File.Delete(path);

                    File.AppendAllText(
                        path,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                        "  " + message + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never break the plugin.
            }
        }

        private static AirAvailabilitySearch BuildSearch(
            string originCode,
            string destinationCode,
            DateTime departureDate)
        {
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

            return search;
        }

        private static AirAvailabilityResponse RunSearch(
            GalileoDesktopFactory factory,
            AirAvailabilitySearch search,
            string carrierCode,
            string flightNumber,
            string originCode,
            string destinationCode,
            DateTime departureDate,
            string passName)
        {
            Log("================================");
            Log("AVAILABILITY SDK REQUEST (" + passName + ")");
            Log(
                $"Carrier={carrierCode} Flight={flightNumber} " +
                $"{originCode}-{destinationCode} Date={departureDate:yyyy-MM-dd}");
            Log("================================");

            try
            {
                return factory.GetAvailability(search);
            }
            catch (Exception ex)
            {
                Log(
                    "AVAILABILITY SDK CALL FAILED (" + passName + "): " +
                    ex.GetType().Name + " - " + ex.Message);
                return null;
            }
        }

        private static AirSegment FindMatch(
            AirAvailabilityResponse response,
            string carrierCode,
            string flightNumber)
        {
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

                    Log(
                        $"AVAILABILITY: matched {carrierCode}{flightNumber} via " +
                        $"CodeshareInfo on a different marketing entry " +
                        $"({codeshareMatch.Carrier}{codeshareMatch.FlightNumber})");
                }
            }

            return matched;
        }

        public static void ClearCache()
        {
            _cache.Clear();
            _ttbCache.Clear();
            _noTerminalAirports.Clear();
        }
    }
}