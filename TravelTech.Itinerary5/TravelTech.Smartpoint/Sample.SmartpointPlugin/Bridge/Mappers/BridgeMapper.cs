using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Windows;
using Travelport.Smartpoint.Controls;
using Travelport.TravelData;
using Travelport.TravelData.UniversalApiAir;
using TravelTech.Smartpoint.Bridge.Models;
using TravelTech.Smartpoint.Bridge.Parsers;
using TravelTech.Smartpoint.Bridge.Parsing;
using TravelTech.Smartpoint.Bridge.Services;
using TravelTech.Smartpoint.Services;

namespace TravelTech.Smartpoint.Bridge.Mappers
{
    public static class BridgeMapper
    {
        public static BridgeDocument Map(BookingFile bookingFile)
        {
            var document = new BridgeDocument();

            // ============================================================
            // DIAGNOSTIC: FILED FARE OBJECT
            // ============================================================

            Debug.WriteLine("===== FILED FARE DIAGNOSTIC =====");

            foreach (var quote in bookingFile.FiledFares)
            {
                Debug.WriteLine(
                    $"FILED FARE QUOTE: " +
                    $"Number={quote.Number} " +
                    $"Fares={quote.Fares?.Count ?? 0}");

                foreach (var fare in quote.Fares)
                {
                    Debug.WriteLine("===== AIR FILED FARE PROPERTY INSPECTION =====");

                    foreach (var prop in typeof(AirFiledFare).GetProperties())
                    {
                        try
                        {
                            var value = prop.GetValue(fare);

                            Debug.WriteLine(
                                $"PROPERTY: {prop.Name} = [{value ?? "<null>"}]");
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine(
                                $"PROPERTY: {prop.Name} = <ERROR: {ex.Message}>");
                        }
                    }

                    Debug.WriteLine(
                        $"AIR FILED FARE: " +
                        $"BaseAmount=[{fare.BaseAmount}] " +
                        $"FareTaxes=[{fare.FareTaxes}] " +
                        $"Taxes=[{fare.Taxes?.Count ?? 0}] " +
                        $"Fees=[{fare.Fees?.Count ?? 0}]");
                }
            }

            Debug.WriteLine("===== END FILED FARE DIAGNOSTIC =====");

            var references = new ReferenceProvider();

            var availabilityService = new SdkAvailabilityService();

            // --------------------------------------------------------4
            // Booking
            // --------------------------------------------------------

            document.Booking.PNR = bookingFile.RecordLocator;

            document.Booking.CreatedDate =
                bookingFile.CreationDate.ToString("yyyy-MM-ddTHH:mm:ss");

            // --------------------------------------------------------
            // Ticketing
            // --------------------------------------------------------

            document.Booking.TicketHasBeenIssued =
                bookingFile.TicketIssue.TicketHaveBeenIssued;

            document.Booking.ETicketExists =
                bookingFile.TicketIssue.ETicketExists;

            document.Booking.TicketIssuanceType =
                bookingFile.TicketIssue.IssuanceType.ToString();

            document.Booking.TicketActionDate =
                bookingFile.TicketIssue.ActionDateTime
                    .ToString("yyyy-MM-ddTHH:mm:ss");


            // --------------------------------------------------------
            // Ticket Number Lookup
            // --------------------------------------------------------

            var ticketLookup = bookingFile.FiledFares
                .SelectMany(q => q.AdditionalPassengerInformation)
                .Where(p => p.Passenger != null)
                .GroupBy(p => p.Passenger)
                .ToDictionary(
                    g => g.Key,
                    g => g.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.TicketNumber))
                          ?.TicketNumber ?? "");


            // --------------------------------------------------------
            // TKNE (Schedule Change / Reissue) Lookup
            // --------------------------------------------------------

            var tkneLookup = bookingFile.ProgrammaticSsrs
                .Where(s =>
                    s.Code == "TKNE" &&
                    !string.IsNullOrWhiteSpace(s.Text))
                .SelectMany(s => s.Passengers.Select(p => new
                {
                    Passenger = p,
                    Ticket = ExtractTicketNumber(s.Text)
                }))
                .GroupBy(x => x.Passenger)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => x.Ticket).FirstOrDefault());


            // --------------------------------------------------------
            // Document.Tickets
            // --------------------------------------------------------

            // Filed Fare tickets

            foreach (var fare in bookingFile.FiledFares)
            {
                foreach (var info in fare.AdditionalPassengerInformation)
                {
                    if (info.Passenger == null ||
                        string.IsNullOrWhiteSpace(info.TicketNumber))
                    {
                        continue;
                    }

                    document.Tickets.Add(new BridgeTicket
                    {
                        TicketNumber = info.TicketNumber,
                        PassengerName =
                            $"{info.Passenger.LastName}/{info.Passenger.FirstName} {info.Passenger.Prefix}".Trim(),
                        Coupon = 0,
                        //Airline = "",
                        Airline = bookingFile.AirSegments.FirstOrDefault()?.Carrier.ToString() ?? "",
                        Status = "Issued"
                    });
                }
            }

            // TKNE tickets (Schedule Change / Reissue)
            foreach (var ssr in bookingFile.ProgrammaticSsrs.Where(s =>
                         s.Code == "TKNE" &&
                         !string.IsNullOrWhiteSpace(s.Text)))
            {

                string ticketNumber = ExtractTicketNumber(ssr.Text);

                int coupon = 0;

                var match = System.Text.RegularExpressions.Regex.Match(ssr.Text, @"C(\d+)");

                if (match.Success)
                {
                    int.TryParse(match.Groups[1].Value, out coupon);
                }

                foreach (var passenger in ssr.Passengers)
                {
                    document.Tickets.Add(new BridgeTicket
                    {
                        TicketNumber = ticketNumber,
                        PassengerName =
                            $"{passenger.LastName}/{passenger.FirstName} {passenger.Prefix}".Trim(),

                        Coupon = coupon,

                        SegmentNumber = ssr.Segment.SegmentNumber,

                        Airline = ssr.Segment?.Carrier?.ToString() ?? "",

                        Status = TicketStatusMapper.Map(ssr.StatusCode)
                    });
                }
            }

            // --------------------------------------------------------
            // HTE Lookup
            // --------------------------------------------------------

            var bookingService = new BookingService();

            ReadOnlyCollection<string> hteLines = null;

            try
            {
                hteLines = (ReadOnlyCollection<string>)bookingService.GetHteLines();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"HTE retrieval failed: {ex}");

                hteLines = new ReadOnlyCollection<string>(
                    new List<string>());
            }

            var hteLookup = HteParser.Parse(hteLines);

            var couponLookup = HteCouponParser.Parse(hteLines);

            var teCommands = HteCommandParser.Parse(hteLines);

            bool hteIsDirectTicket =
                hteLines.Any(l =>
                    l.IndexOf("TKT:", StringComparison.OrdinalIgnoreCase) >= 0);

            Debug.WriteLine("hteIsDirectTicket = " + hteIsDirectTicket);
            Debug.WriteLine("TE COMMAND COUNT = " + teCommands.Count);

            if (!hteIsDirectTicket)
            {

                int loop = 0;

                // Build identities once
                var identities = TicketIdentityResolver.Build(document.Tickets);

                foreach (var te in teCommands)
                {
                    loop++;

                    Debug.WriteLine($"Executing {te.Command} for Ticket {te.TicketNumber}");
                    Debug.WriteLine("TE LOOP TICKET = " + te.TicketNumber);

                    ReadOnlyCollection<string> teLines;

                    try
                    {
                        teLines = (ReadOnlyCollection<string>)
                            bookingService.GetTeLines(te.Command);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("FAILED EXECUTING " + te.Command);
                        Debug.WriteLine(ex.ToString());
                        throw;
                    }


                    ApplyFareFromTeLines(
                        teLines,
                        document.Booking);

                    //throw new InvalidOperationException("REACHED SDK BLOCK");

                    // Retrieve SDK ticket for this TE ticket
                    var sdkService = new SdkTicketRetrievalService();

                    var sdkResponse = sdkService.GetTicket(te.TicketNumber);

                    // Map SDK response into Bridge models
                    List<BridgeTicket> sdkBridgeTickets = null;

                    if (sdkResponse != null)
                    {
                        Debug.WriteLine("BEFORE MAP");

                        var sdkBridgeMapper = new SdkBridgeMapper();

                        sdkBridgeTickets = sdkBridgeMapper.Map(
                            sdkResponse,
                            te.TicketNumber);

                        Debug.WriteLine("AFTER MAP");
                    }



                    var teCouponLookup = HteCouponParser.Parse(teLines);
                    var teCouponDetails = HteCouponParser.ParseDetailed(teLines);

                    var conjunctionOwners = ConjunctionResolver.Parse(teLines);

                    var htdTickets = HtdParser.ParseDetailed(teLines);
                    Debug.WriteLine("HTD Tickets Parsed = " + htdTickets.Count);

                    var hsrTickets = HsrParser.ParseDetailed(teLines);
                    Debug.WriteLine("HSR Tickets Parsed = " + hsrTickets.Count);

                    var referenceTickets = ReferenceDataEngine.Build(htdTickets, hsrTickets, teCouponDetails);


                    // Locate the identity that owns this HTE ticket

                    var normalizedTicket = TicketIdentityResolver.NormalizeTicket(te.TicketNumber);

                    var identity = TicketIdentityResolver.FindByBaseTicket(
                        identities,
                        normalizedTicket);

                    if (identity == null)
                    {
                        var built = TicketIdentityResolver.Build(
                            document.Tickets.Where(t =>
                                TicketIdentityResolver.NormalizeTicket(t.TicketNumber) == normalizedTicket));

                        identity = built.FirstOrDefault();
                    }

                    if (identity != null)
                    {
                        // Remember the HTE alias
                        TicketIdentityResolver.AddHteTicket(identity, te.TicketNumber);

                        // A conjunction ticket set spans multiple physical
                        // documents (e.g. ...801 and ...802). Build() groups
                        // document.Tickets by EXACT ticket number, so each
                        // document currently becomes its own separate,
                        // unlinked identity - nothing tells it they belong
                        // together. conjunctionOwners already knows every
                        // distinct document number in this set (derived from
                        // the raw *TE text), so register each one as an
                        // alias of this identity. Without this, matchingTickets
                        // below only ever finds the document te.TicketNumber
                        // happened to be retrieved for, and every other
                        // document in the conjunction set is silently skipped.
                        foreach (var docTicketNumber in conjunctionOwners
                            .Select(o => o.TicketNumber)
                            .Where(n => !string.IsNullOrWhiteSpace(n))
                            .Distinct(StringComparer.OrdinalIgnoreCase))
                        {
                            TicketIdentityResolver.AddHteTicket(identity, docTicketNumber);
                        }
                    }

                    // NOTE: previously this loop also added detail.ExchangedFor
                    // and detail.OriginalIssue into identity.BaseTickets. That
                    // conflates two different relationships: "another
                    // document of the SAME conjunction ticket" (which
                    // conjunctionOwners already handles above) vs. "a
                    // completely different, earlier ticket that this one was
                    // reissued from" (a separate transaction with its own,
                    // independent coupon numbering). Merging the latter into
                    // this identity caused unrelated tickets - each with
                    // their own coupon 1/2/4 - to collide during matching.
                    // ExchangedFor/OriginalIssue are still recorded per-ticket
                    // below (for display) - they just no longer affect which
                    // tickets get merged together for coupon/segment matching.


                    // Resolve all bridge tickets belonging to this identity
                    var matchingTickets = document.Tickets
                        .Where(t => identity != null &&
                                    TicketIdentityResolver.Matches(identity, t.TicketNumber))
                        .ToList();

                    Debug.WriteLine(
                        "IDENTITY FOUND = " + (identity != null));

                    Debug.WriteLine(
                        "MATCH COUNT = " + matchingTickets.Count);

                    // Backfill any coupon that conjunctionOwners (built from
                    // the real *TE text) knows about but that has no
                    // document.Tickets row at all. document.Tickets is
                    // originally seeded from TKNE SSR remarks - one row per
                    // remark - so a real coupon on a conjunction document
                    // can simply have no corresponding row if the PNR never
                    // carried a TKNE remark for it. Without this, that
                    // coupon silently disappears from the itinerary even
                    // though the host clearly reports it.

                    string samplePassengerName = matchingTickets
                        .Select(t => t.PassengerName)
                        .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? "";

                    // When identity is null (e.g. an earlier, non-conjunction ticket like
                    // 2293006400286 that never got a document.Tickets seed row), matchingTickets
                    // is empty here, so there's nothing to source a passenger name from. The raw
                    // *TE text always carries "TKT: ... NAME: LAST/FIRST" on its own header line
                    // regardless - fall back to that instead of leaving backfilled rows blank.

                    if (string.IsNullOrWhiteSpace(samplePassengerName))
                    {
                        samplePassengerName = ExtractPassengerNameFromTeLines(teLines);
                    }

                    foreach (var owner in conjunctionOwners)
                    {
                        bool alreadyExists = matchingTickets.Any(t =>
                            t.Coupon == owner.CouponNumber &&
                            string.Equals(
                                TicketIdentityResolver.NormalizeTicket(t.TicketNumber),
                                TicketIdentityResolver.NormalizeTicket(owner.TicketNumber),
                                StringComparison.OrdinalIgnoreCase));

                        if (alreadyExists)
                            continue;

                        var backfilled = new BridgeTicket
                        {
                            TicketNumber = owner.TicketNumber,
                            PassengerName = samplePassengerName,
                            Coupon = owner.CouponNumber,
                            Airline = bookingFile.AirSegments
                                .Select(s => s.Carrier.ToString())
                                .FirstOrDefault(name =>
                                    name.StartsWith(owner.CarrierCode, StringComparison.OrdinalIgnoreCase))
                                ?? owner.CarrierCode,
                            Status = ""
                        };

                        document.Tickets.Add(backfilled);
                        matchingTickets.Add(backfilled);
                    }

                    ApplyCouponStatuses(
                        matchingTickets,
                        teCouponLookup,
                        document.Tickets);

                    foreach (var detail in teCouponDetails)
                    {

                        var ticket = matchingTickets.FirstOrDefault(t =>
                            t.Coupon == detail.Coupon &&
                            string.Equals(
                                TicketIdentityResolver.NormalizeTicket(t.TicketNumber),
                                TicketIdentityResolver.NormalizeTicket(detail.TicketNumber),
                                StringComparison.OrdinalIgnoreCase));

                        if (ticket == null)
                        {
                            ticket = FindMatchingTicket(
                                matchingTickets,
                                detail.Coupon);
                        }

                        if (ticket == null)
                            continue;
                        {
                            if (!string.IsNullOrWhiteSpace(detail.OriginalIssue))
                                ticket.OriginalIssue = detail.OriginalIssue;

                            if (!string.IsNullOrWhiteSpace(detail.ExchangedFor))
                                ticket.ExchangedFor = detail.ExchangedFor;

                            if (!string.IsNullOrWhiteSpace(detail.RecordLocator))
                                ticket.RecordLocator = detail.RecordLocator;


                            var sdkTicket = FindMatchingSdkTicket(
                                sdkBridgeTickets,
                                ticket,
                                conjunctionOwners);

                            // Temporary fallback for conjunction tickets
                            if (sdkTicket == null &&
                                sdkBridgeTickets != null)
                            {
                                sdkTicket = sdkBridgeTickets.FirstOrDefault(x =>
                                    x.Coupon == ticket.Coupon &&
                                    x.Segment != null &&
                                    string.Equals(
                                        x.Segment.CarrierCode,
                                        detail.Airline,
                                        StringComparison.OrdinalIgnoreCase) &&
                                    x.Segment.FlightNumber.ToString("0000") ==
                                        detail.FlightNumber.PadLeft(4, '0'));
                            }

                            if (sdkTicket != null)
                            {
                                ticket.TicketDetails = sdkTicket.TicketDetails;
                                ticket.Segment = sdkTicket.Segment;
                                ticket.ExchangeTickets = sdkTicket.ExchangeTickets;
                            }
                        }

                    }
                }

                Debug.WriteLine("===== DOCUMENT TICKETS =====");

                foreach (var t in document.Tickets)
                {
                    Debug.WriteLine(
                        $"Ticket=[{t.TicketNumber}]  " +
                        $"Coupon={t.Coupon}  " +
                        $"Passenger=[{t.PassengerName}]  " +
                        $"Segment=[{(t.Segment == null ? "NULL" : $"{t.Segment.CarrierCode}{t.Segment.FlightNumber}")}]");
                }
            }

            Debug.WriteLine("hteIsDirectTicket = " + hteIsDirectTicket);

            if (hteIsDirectTicket)
            {
                var directCouponLookup = HteCouponParser.Parse(hteLines);
                var directCouponDetails = HteCouponParser.ParseDetailed(hteLines);

                var directFiledFare =
    bookingFile.FiledFares
        .SelectMany(q => q.Fares)
        .FirstOrDefault();

                if (directFiledFare != null)
                {
                    document.Booking.BaseFare =
                        (decimal)directFiledFare.BaseAmount;

                    document.Booking.Taxes =
                        (decimal)directFiledFare.TaxAmount;

                    document.Booking.TotalFare =
                        (decimal)directFiledFare.TotalAmount;

                    document.Booking.Currency =
                        directFiledFare.TotalAmountCurrency;

                    Debug.WriteLine(
                        "DIRECT FILED FARE APPLIED: " +
                        $"Base=[{directFiledFare.BaseAmount}] " +
                        $"Taxes=[{directFiledFare.TaxAmount}] " +
                        $"Total=[{directFiledFare.TotalAmount}] " +
                        $"Currency=[{directFiledFare.TotalAmountCurrency}]");
                }
                else
                {
                    Debug.WriteLine(
                        "DIRECT FILED FARE: No AirFiledFare found.");
                }

                Debug.WriteLine("===== DIRECT TE COMMAND DIAGNOSTIC =====");

                string ticketNumber = "";
                string passengerName = "";

                foreach (var line in hteLines)
                {
                    if (string.IsNullOrWhiteSpace(ticketNumber))
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(
                            line,
                            @"\b(\d{3})\s+(\d{4})\s+(\d{6})\b");

                        if (match.Success)
                        {
                            ticketNumber =
                                match.Groups[1].Value +
                                match.Groups[2].Value +
                                match.Groups[3].Value;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(passengerName) &&
                        line.IndexOf("NAME:", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var index = line.IndexOf("NAME:", StringComparison.OrdinalIgnoreCase);

                        if (index >= 0)
                            passengerName = line.Substring(index + 5).Trim();
                    }
                }

                var directTicketNumbers = directCouponDetails
                    .Select(x => TicketIdentityResolver.NormalizeTicket(x.TicketNumber))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var matchingTickets = document.Tickets
                    .Where(t =>
                        directTicketNumbers.Contains(
                            TicketIdentityResolver.NormalizeTicket(t.TicketNumber),
                            StringComparer.OrdinalIgnoreCase))
                    .ToList();

                bool isConjunctionDirectTicket =
                    directTicketNumbers.Count > 1;


                if (isConjunctionDirectTicket)
                {
                    foreach (var detail in directCouponDetails)
                    {
                        bool exists = matchingTickets.Any(t =>
                        t.Coupon == detail.Coupon &&
                        string.Equals(
                            TicketIdentityResolver.NormalizeTicket(t.TicketNumber),
                            TicketIdentityResolver.NormalizeTicket(detail.TicketNumber),
                            StringComparison.OrdinalIgnoreCase));

                        if (exists)
                            continue;

                        var backfilled = new BridgeTicket
                        {
                            TicketNumber = TicketIdentityResolver.NormalizeTicket(detail.TicketNumber),
                            PassengerName = passengerName,
                            Airline = bookingFile.AirSegments.FirstOrDefault()?.Carrier.ToString() ?? "",
                            Coupon = detail.Coupon,
                            SegmentNumber = detail.Coupon
                        };

                        document.Tickets.Add(backfilled);
                        matchingTickets.Add(backfilled);
                    }
                }

                if (!matchingTickets.Any() && directCouponDetails.Count == 0)
                {
                    var template = new BridgeTicket
                    {
                        TicketNumber = ticketNumber,
                        PassengerName = passengerName,
                        Airline = bookingFile.AirSegments.FirstOrDefault()?.Carrier.ToString() ?? "",
                        Coupon = 0
                    };

                    document.Tickets.Add(template);
                    matchingTickets.Add(template);
                }

                Debug.WriteLine("===== DIRECT COUPON LOOKUP =====");

                foreach (var kv in directCouponLookup)
                {
                    Debug.WriteLine($"Coupon={kv.Key} Status={kv.Value}");
                }

                //ApplyCouponStatuses(
                //    matchingTickets,
                //    directCouponLookup,
                //    document.Tickets);

                foreach (var detail in directCouponDetails)
                {
                    Debug.WriteLine(
                        $"DETAIL: Ticket={detail.TicketNumber} Coupon={detail.Coupon} Status={detail.Status}");

                    var ticket = matchingTickets.FirstOrDefault(t =>
                        t.Coupon == detail.Coupon &&
                        string.Equals(
                            TicketIdentityResolver.NormalizeTicket(t.TicketNumber),
                            TicketIdentityResolver.NormalizeTicket(detail.TicketNumber),
                            StringComparison.OrdinalIgnoreCase));

                    if (ticket != null)
                    {
                        Debug.WriteLine(
                            $"DIRECT STATUS: Ticket={detail.TicketNumber} Coupon={detail.Coupon} Status={detail.Status}");
                        ticket.Status = TicketStatusMapper.Map(detail.Status);
                    }
                }

                Debug.WriteLine("===== STATUS AFTER APPLY =====");

                foreach (var t in matchingTickets)
                {
                    Debug.WriteLine(
                        $"{t.TicketNumber} CPN={t.Coupon} STATUS={t.Status}");
                }


                // Retrieve SDK ticket once for the direct HTE ticket
                var sdkService = new SdkTicketRetrievalService();

                var sdkResponse = sdkService.GetTicket(ticketNumber);

                List<BridgeTicket> sdkBridgeTickets = null;

                if (sdkResponse != null)
                {
                    var sdkBridgeMapper = new SdkBridgeMapper();

                    sdkBridgeTickets = sdkBridgeMapper.Map(
                        sdkResponse,
                        ticketNumber);
                }

                Debug.WriteLine("===== MATCHING TICKETS =====");

                foreach (var t in matchingTickets)
                {
                    Debug.WriteLine(
                        $"{t.TicketNumber}  Coupon={t.Coupon}  Segment={t.SegmentNumber}");
                }

                foreach (var detail in directCouponDetails)
                {
                    Debug.WriteLine(
                        $"DETAIL -> Ticket={detail.TicketNumber} Coupon={detail.Coupon} Flight={detail.Airline}{detail.FlightNumber}");

                    var ticket = matchingTickets.FirstOrDefault(t =>
                        t.Coupon == detail.Coupon &&
                        string.Equals(
                            TicketIdentityResolver.NormalizeTicket(t.TicketNumber),
                            TicketIdentityResolver.NormalizeTicket(detail.TicketNumber),
                            StringComparison.OrdinalIgnoreCase));

                    if (ticket == null)
                    {
                        ticket = FindMatchingTicket(
                            matchingTickets,
                            detail.Coupon);
                    }

                    if (ticket == null)
                    {
                        Debug.WriteLine("MATCH -> NULL");
                        continue;
                    }

                    Debug.WriteLine("MATCH -> " + ticket.TicketNumber);

                    ticket.OriginalIssue = detail.OriginalIssue;
                    ticket.ExchangedFor = detail.ExchangedFor;
                    ticket.RecordLocator = detail.RecordLocator;

                    if (sdkBridgeTickets != null)
                    {
                        var sdkTicket = sdkBridgeTickets.FirstOrDefault(x =>
                            x.Coupon == ticket.Coupon &&
                            x.Segment != null &&
                            string.Equals(
                                x.Segment.CarrierCode,
                                detail.Airline,
                                StringComparison.OrdinalIgnoreCase) &&
                            x.Segment.FlightNumber.ToString("0000") ==
                                detail.FlightNumber.PadLeft(4, '0'));

                        if (sdkTicket != null)
                        {
                            Debug.WriteLine(
                                $"SDK MERGE -> Ticket=[{ticket.TicketNumber}] Coupon={ticket.Coupon} Passenger=[{ticket.PassengerName}]");

                            ticket.TicketDetails = sdkTicket.TicketDetails;
                            ticket.Segment = sdkTicket.Segment;
                            ticket.ExchangeTickets = sdkTicket.ExchangeTickets;
                        }
                    }
                }
            }

            // --------------------------------------------------------
            // Existing Ticket Numbers in HTE
            // --------------------------------------------------------

            var existingTicketNumbers = new HashSet<string>(
                document.Tickets
                    .Where(t => !string.IsNullOrWhiteSpace(t.TicketNumber))
                    .Select(t => t.TicketNumber));


            // --------------------------------------------------------
            // Passengers
            // --------------------------------------------------------

            foreach (var passenger in bookingFile.Passengers)
            {
                string ticketNumber = "";

                string hteKey = HteParser.BuildBookingLookupKey(
                    passenger.LastName,
                    passenger.FirstName);


                if (ticketLookup.TryGetValue(passenger, out var filedFareTicket) &&
                    !string.IsNullOrWhiteSpace(filedFareTicket))
                {
                    ticketNumber = filedFareTicket;
                }
                else if (tkneLookup.TryGetValue(passenger, out var tkneTicket) &&
                         !string.IsNullOrWhiteSpace(tkneTicket))
                {
                    ticketNumber = tkneTicket;
                }
                else if (hteLookup.TryGetValue(hteKey, out var hteTicket) &&
                        !string.IsNullOrWhiteSpace(hteTicket))
                {
                    Debug.WriteLine(
                        $"HTE MATCH SUCCESS => {hteKey} = {hteTicket}");

                    ticketNumber = hteTicket;
                }
                else
                {
                    Debug.WriteLine(
                        $"HTE MATCH FAILED => {hteKey}");
                }

                var (splitFirstName, splitTitle) = SplitEmbeddedTitle(
                    passenger.FirstName, passenger.Prefix);

                var bridgePassenger = new BridgePassenger
                {
                    Title = splitTitle,
                    FirstName = splitFirstName,
                    MiddleName = passenger.MiddleName ?? "",
                    LastName = passenger.LastName,
                    PassengerType = passenger.PassengerType.ToString(),
                    TicketNumber = ticketNumber,
                    FrequentFlyerNumber = passenger.FrequentFlyerCards?.FirstOrDefault()?.Number ?? ""
                };

                document.Passengers.Add(bridgePassenger);
            }

            // --------------------------------------------------------
            // HTE Ticket Fallback
            // --------------------------------------------------------

            foreach (var passenger in document.Passengers)
            {
                if (string.IsNullOrWhiteSpace(passenger.TicketNumber))
                    continue;

                if (existingTicketNumbers.Contains(passenger.TicketNumber))
                    continue;

                var ticket = new BridgeTicket
                {
                    TicketNumber = passenger.TicketNumber,
                    PassengerName = $"{passenger.LastName}/{passenger.FirstName} {passenger.Title}".Trim(),
                    Coupon = 0,
                    Airline = bookingFile.AirSegments.FirstOrDefault()?.Carrier.ToString() ?? "",
                    Status = "Issued"
                };

                document.Tickets.Add(ticket);

                existingTicketNumbers.Add(passenger.TicketNumber);

                // Enrich HTE fallback ticket immediately

                var te = teCommands.FirstOrDefault(x =>
                    string.Equals(
                        x.TicketNumber,
                        ticket.TicketNumber,
                        StringComparison.OrdinalIgnoreCase));

                if (te != null)
                {
                    var teLines = bookingService.GetTeLines(te.Command);

                    var teCouponLookup = HteCouponParser.Parse(teLines);
                    var teCouponDetails = HteCouponParser.ParseDetailed(teLines);

                    bool isExchangeTicket = teCouponDetails.Any(d =>
                        !string.IsNullOrWhiteSpace(d.ExchangedFor) ||
                        !string.IsNullOrWhiteSpace(d.OriginalIssue));

                    Debug.WriteLine(
                        $"EXCHANGE TICKET = {isExchangeTicket}");

                    ApplyCouponStatuses(
                        new List<BridgeTicket> { ticket },
                        teCouponLookup,
                        document.Tickets);

                    var fallbackSdkService = new SdkTicketRetrievalService();

                    var fallbackSdkResponse = fallbackSdkService.GetTicket(ticket.TicketNumber);

                    if (fallbackSdkResponse != null)
                    {
                        var fallbackSdkBridgeMapper = new SdkBridgeMapper();

                        var fallbackSdkBridgeTickets =
                            fallbackSdkBridgeMapper.Map(
                                fallbackSdkResponse,
                                ticket.TicketNumber);

                        var sdkTicket = fallbackSdkBridgeTickets.FirstOrDefault(t =>
                            t.Coupon == ticket.Coupon);

                        if (sdkTicket != null)
                        {
                            ticket.TicketDetails = sdkTicket.TicketDetails;
                            ticket.Segment = sdkTicket.Segment;
                            ticket.ExchangeTickets = sdkTicket.ExchangeTickets;
                        }
                    }

                    foreach (var detail in teCouponDetails.Where(d => d.Coupon == ticket.Coupon))
                    {
                        if (!string.IsNullOrWhiteSpace(detail.OriginalIssue))
                            ticket.OriginalIssue = detail.OriginalIssue;

                        if (!string.IsNullOrWhiteSpace(detail.ExchangedFor))
                            ticket.ExchangedFor = detail.ExchangedFor;

                        if (!string.IsNullOrWhiteSpace(detail.RecordLocator))
                            ticket.RecordLocator = detail.RecordLocator;
                    }
                }
            }


            // --------------------------------------------------------
            // Segments
            // --------------------------------------------------------

            var firstReturnSegment = bookingFile.GetAirFirstReturnSegment();

            foreach (var segment in bookingFile.AirSegments)
            {
                var fromAirport = references.GetAirport(segment.Origin.ToString());
                var toAirport = references.GetAirport(segment.Destination.ToString());

                // TEMP DIAGNOSTIC - remove once we know why Aircraft is blank.
                System.Diagnostics.Debug.WriteLine(
                    $"AIRCRAFT DIAGNOSTIC: Segment={segment.FlightNumber} " +
                    $"RawEquipmentType=[{segment.EquipmentType?.ToString() ?? "NULL"}] " +
                    $"CacheEquipmentTypeCount={references.EquipmentTypeCacheCount}");

                var aircraft = references.GetAircraft(segment.EquipmentType?.ToString());

                // NEW: live availability search. Unlike the plain PNR retrieval, this
                // actually returns equipment type (confirmed via SDK docs) and rides on
                // the same already-authenticated terminal session as everything else in
                // this plugin - no separate UniversalAPI credentials needed.
                //
                // Availability search is inherently forward-looking - it answers "what's
                // sellable right now", not "what already flew". Confirmed via testing: a
                // past-dated segment gets rejected outright by the host (TransactionErrorCode
                // 25), and even a same-day-but-already-departed segment returns unrelated
                // connecting flights for the next day instead of the actual booked flight.
                // So only bother calling this for segments that haven't departed yet -
                // historical segments just stay blank (DecodeSection/cache fallback below
                // will also come up empty for those, but at least we skip the
                // guaranteed-to-fail host round-trip).
                string availabilityAircraft = "";
                string availabilityOriginTerminal = "";
                string availabilityDestinationTerminal = "";

                if (segment.StartDateTime.Date >= DateTime.Today)
                {
                    try
                    {
                        var availabilitySegment =
                            availabilityService.GetAvailabilitySegment(
                                segment.Carrier,
                                segment.FlightNumber.ToString(),
                                segment.Origin?.ToString(),
                                segment.Destination?.ToString(),
                                segment.StartDateTime);

                        if (availabilitySegment?.EquipmentType != null)
                        {
                            var availabilityAircraftInfo =
                                references.GetAircraft(
                                    availabilitySegment.EquipmentType.ToString());

                            availabilityAircraft =
                                availabilityAircraftInfo?.Name
                                ?? availabilitySegment.EquipmentType.ToString();
                        }

                        // Same story as EquipmentType above - the plain PNR retrieval doesn't
                        // carry terminal info either, but the live availability response does
                        // (confirmed: the raw response XML had StartTerminal/EndTerminal on
                        // every AvailFlt element).
                        availabilityOriginTerminal = availabilitySegment?.OriginTerminal ?? "";

                        availabilityDestinationTerminal = availabilitySegment?.DestinationTerminal ?? "";
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("Availability aircraft lookup failed: " + ex.Message);
                    }
                }
                else
                {
                    Debug.WriteLine(
                        $"AVAILABILITY: skipping past-dated segment " +
                        $"{segment.FlightNumber} ({segment.StartDateTime:yyyy-MM-dd})");
                }


                document.Segments.Add(
                    new BridgeSegment
                    {
                        SegmentNumber = segment.SegmentNumber,

                        MarketingAirline = segment.Carrier.ToString(),
                        OperatingAirline = segment.Carrier.ToString(),
                        FlightNumber = segment.FlightNumber.ToString(),

                        IsFirstReturnSegment =
                            firstReturnSegment != null &&
                            ReferenceEquals(segment, firstReturnSegment),

                        BookingClass = segment.BookingClass ?? "",

                        CabinClassName = references.GetCabinClassName(
                            segment.Carrier?.Code, segment.BookingClass) ?? "",

                        Status = segment.SegmentStatusCode,

                        Aircraft = !string.IsNullOrWhiteSpace(availabilityAircraft)
                            ? availabilityAircraft
                            : (aircraft?.Name ?? segment.EquipmentType?.ToString() ?? ""),

                        FromAirport = segment.Origin.ToString(),
                        FromAirportName = fromAirport?.AirportName ?? "",
                        FromCity = fromAirport?.CityName ?? "",
                        FromCountry = fromAirport?.CountryName ?? "",

                        ToAirport = segment.Destination.ToString(),
                        ToAirportName = toAirport?.AirportName ?? "",
                        ToCity = toAirport?.CityName ?? "",
                        ToCountry = toAirport?.CountryName ?? "",

                        DepartureTerminal = !string.IsNullOrWhiteSpace(availabilityOriginTerminal)
                            ? availabilityOriginTerminal
                            : (segment.OriginTerminal ?? ""),

                        ArrivalTerminal = !string.IsNullOrWhiteSpace(availabilityDestinationTerminal)
                            ? availabilityDestinationTerminal
                            : (segment.DestinationTerminal ?? ""),

                        DepartureTime = segment.StartDateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                        ArrivalTime = segment.EndDateTime.ToString("yyyy-MM-ddTHH:mm:ss"),

                    });
            }

            // --------------------------------------------------------
            // Contacts
            // --------------------------------------------------------

            foreach (var phone in bookingFile.PhoneNumbers)
            {
                if (!string.IsNullOrWhiteSpace(phone.PhoneNumber))
                {
                    document.Contacts.Add(
                        new BridgeContact
                        {
                            Type = "Phone",
                            Value = phone.PhoneNumber
                        });
                }
            }

            foreach (var email in bookingFile.EmailAddresses)
            {
                if (!string.IsNullOrWhiteSpace(email.Address))
                {
                    document.Contacts.Add(
                        new BridgeContact
                        {
                            Type = "Email",
                            Value = email.Address
                        });
                }
            }

            // --------------------------------------------------------
            // Vendor Remarks
            // --------------------------------------------------------

            foreach (var remark in bookingFile.VendorRemarks)
            {
                document.Remarks.Add(
                    new BridgeRemark
                    {
                        Category = remark.VendorType.ToString(),

                        VendorCode = remark.VendorCode ?? "",

                        Text = remark.Remark ?? "",

                        CreatedDate =
                            remark.CreatedDateTime
                                .ToString("yyyy-MM-ddTHH:mm:ss")
                    });
            }

            // --------------------------------------------------------
            // Manual SSRs
            // --------------------------------------------------------

            Debug.WriteLine($"MANUAL SSR COUNT = {bookingFile.ManualSsrs.Count()}");

            foreach (var ssr in bookingFile.ManualSsrs)
            {
                // TEMP DIAGNOSTIC - remove once we've confirmed Meal/Wheelchair/FF
                // SSRs are actually present in ManualSsrs and being picked up correctly.
                Debug.WriteLine(
                    $"MANUAL SSR: Code=[{ssr.Code}] Status=[{ssr.StatusCode}] " +
                    $"Vendor=[{ssr.VendorCode}] Text=[{ssr.Text}]");

                document.Services.Add(
                    new BridgeService
                    {
                        Code = ssr.Code ?? "",

                        Status = TicketStatusMapper.Map(ssr.StatusCode),

                        VendorCode = ssr.VendorCode ?? "",

                        PassengerName =
                            $"{ssr.TextLastName}/{ssr.TextFirstName}".Trim(),

                        RawText = ssr.Text ?? "",

                        PassportNumber =
                            ssr.TextMaskedPassportNumber ?? "",

                        Nationality =
                            ssr.TextNationalityCode ?? "",

                        PassportExpiry =
                            ssr.TextPassportExpirationDate ?? "",

                        Email =
                            ssr.TextEmailAddress ?? "",

                        Mobile =
                            ssr.TextMobileNumber ?? ""
                    });
            }

            // --------------------------------------------------------
            // Programmatic SSRs (SEGMENT/PASSENGER RELATED in the raw PNR text -
            // VGML, WCHR, TKNE, etc.) - a genuinely different SDK collection from
            // ManualSsrs above (which only covers MANUAL SSR DATA / free-text
            // entries like SSRDOCS).
            Debug.WriteLine($"PROGRAMMATIC SSR COUNT = {bookingFile.ProgrammaticSsrs.Count()}");

            foreach (var ssr in bookingFile.ProgrammaticSsrs)
            {
                Debug.WriteLine(
                    $"PROGRAMMATIC SSR: Code=[{ssr.Code}] Status=[{ssr.StatusCode}] " +
                    $"Vendor=[{ssr.VendorCode}] Text=[{ssr.Text}]");

                var passenger = ssr.Passengers?.FirstOrDefault();

                document.Services.Add(
                    new BridgeService
                    {
                        Code = ssr.Code ?? "",
                        Status = ssr.StatusCode ?? "",
                        VendorCode = ssr.VendorCode ?? "",
                        PassengerName = passenger != null
                            ? $"{passenger.LastName}/{passenger.FirstName} {passenger.Prefix}".Trim()
                            : "",
                        RawText = ssr.Text ?? ""
                    });
            }

            // --------------------------------------------------------
            // OSI remarks (OTHER SUPPLEMENTARY INFORMATION / CARRIER RELATED -
            // CTCM/CTCE contact details) - a third distinct SDK collection.
            Debug.WriteLine($"OSI REMARK COUNT = {bookingFile.OtherSupplementaryInformationRemarks.Count()}");

            foreach (var osi in bookingFile.OtherSupplementaryInformationRemarks)
            {
                Debug.WriteLine($"OSI REMARK: Carrier=[{osi.Carrier}] Message=[{osi.Message}]");

                var message = osi.Message ?? "";
                var parts = message.Split(new[] { ' ' }, 2);
                var code = parts.Length > 0 ? parts[0] : "";
                var detail = parts.Length > 1 ? parts[1] : "";

                document.Services.Add(
                    new BridgeService
                    {
                        Code = code,
                        VendorCode = osi.Carrier?.ToString() ?? "",
                        RawText = detail
                    });
            }

            // *SD seat assignments. Done as a single pass over the complete
            // document.Tickets list here, rather than inside either of the two
            // ticket-building branches above - that's what caused the *FQ baggage
            // overlay bug (only one of the two branches ever ran, so the overlay
            // silently missed direct-ticket PNRs). Running it once, after every
            // possible path has finished building document.Tickets, avoids that
            // entirely.
            try
            {
                var sdLines = bookingService.GetSdLines();
                var seatAssignments = SdSeatParser.Parse(sdLines);

                foreach (var ticket in document.Tickets)
                {
                    var lastName = (ticket.PassengerName ?? "")
                        .Split('/')
                        .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p)) ?? "";

                    var match = seatAssignments.FirstOrDefault(a =>
                        a.SegmentNumber == ticket.Coupon &&
                        !string.IsNullOrWhiteSpace(lastName) &&
                        a.PassengerName.IndexOf(lastName, StringComparison.OrdinalIgnoreCase) >= 0);

                    if (match != null)
                    {
                        ticket.SeatNumber = match.SeatNumber;

                        Debug.WriteLine(
                            $"SD SEAT OVERLAY: Ticket={ticket.TicketNumber} " +
                            $"Coupon={ticket.Coupon} -> Seat={match.SeatNumber}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SD retrieval failed: {ex}");
            }

            // --------------------------------------------------------
            // EMDs (Electronic Miscellaneous Documents) - ASVC Fallback
            // --------------------------------------------------------
            if (bookingFile.ProgrammaticSsrs != null)
            {
                var asvcSsrs = bookingFile.ProgrammaticSsrs.Where(ssr => ssr.Code == "ASVC");

                foreach (var ssr in asvcSsrs)
                {
                    string rawText = ssr.Text ?? "";
                    string extractedTicket = "";
                    string couponNumber = "1"; // Default fallback

                    // 1. Extract Associated Ticket/EMD Number.
                    // Different carriers/hosts use different separator characters before
                    // this number - confirmed two real variants already ("/A/0791941761884C1"
                    // vs a bare "//9101941762937C1"), and there's no reliable way to
                    // enumerate every one a given carrier might use. Anchoring on the
                    // NUMBER'S OWN SHAPE instead - a 13-digit document number immediately
                    // followed by its coupon suffix (C1, C2, etc.) - works regardless of
                    // what precedes it (slash, space, letter, or anything else).
                    var ticketMatch = System.Text.RegularExpressions.Regex.Match(
                        rawText, @"(\d{13})C\d+\s*$");
                    if (ticketMatch.Success)
                    {
                        extractedTicket = ticketMatch.Groups[1].Value;
                    }

                    // 2. Extract Coupon Number if specified in the text (e.g., C2 or /C2)
                    var couponMatch = System.Text.RegularExpressions.Regex.Match(rawText, @"C(\d+)");
                    if (couponMatch.Success)
                    {
                        couponNumber = couponMatch.Groups[1].Value;
                    }

                    // 3. Resolve the correct passenger for this specific SSR
                    // Travelport SDK links SSRs to specific passengers in the PNR
                    string passengerName = "";
                    if (ssr.Passengers != null && ssr.Passengers.Any())
                    {
                        var p = ssr.Passengers.First();
                        passengerName = $"{p.LastName} {p.FirstName}".Trim();
                    }

                    // Extract just the baggage weight/allowance phrase (e.g.
                    // "UPTO88LB40KG BAGGAGE", "10 KGS EXCESS BAGGAGE") for Description,
                    // instead of showing the entire raw ASVC line. Anchors on the LAST "/"
                    // before the word BAGGAGE and captures whatever descriptive text sits
                    // between them - deliberately NOT tied to specific wording (UPTO, LB,
                    // KG vs KGS, word order), since different carriers/hosts phrase this
                    // differently. Falls back to the full raw text for non-baggage ASVC
                    // types, so nothing goes silently blank for those.
                    var baggageMatches = System.Text.RegularExpressions.Regex.Matches(
                        rawText, @"/([A-Z0-9\s.]*BAGGAGE)",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    string description = baggageMatches.Count > 0
                        ? baggageMatches[baggageMatches.Count - 1].Groups[1].Value.Trim()
                        : rawText;

                    document.Emds.Add(new BridgeEmd
                    {
                        EmdNumber = extractedTicket, // Populated if the host returns an explicit EMD document number
                        Type = rawText.Contains("PDBG") ? "EMD-A" : "EMD-S", // EMD-A for baggage/seats, EMD-S for fees
                        PassengerName = passengerName,
                        Coupon = int.TryParse(couponNumber, out var cpn) ? cpn : 1,
                        Rfisc = "",
                        Description = description,
                        Value = "",
                        IssueDate = "",
                        Status = ssr.StatusCode ?? "",
                        AssociatedTicketNumber = extractedTicket,
                        RawText = rawText
                    });
                }
            }
            // ---> END OF EMD SECTION <---

            // ------------------------------------------------------------
            // Booking Fare
            // Use the first ticket that contains a valid total fare.
            // Do not sum ticket fares because multiple coupons/tickets
            // can represent the same booking fare.
            // ------------------------------------------------------------

            Debug.WriteLine("===== FINAL BOOKING FARE DIAGNOSTIC =====");

            foreach (var ticket in document.Tickets)
            {
                Debug.WriteLine(
                    $"FINAL FARE TICKET: " +
                    $"Ticket=[{ticket.TicketNumber}] " +
                    $"Coupon=[{ticket.Coupon}] " +
                    $"HasDetails=[{ticket.TicketDetails != null}] " +
                    $"Base=[{ticket.TicketDetails?.BaseFare}] " +
                    $"Equivalent=[{ticket.TicketDetails?.EquivalentFare}] " +
                    $"Taxes=[{ticket.TicketDetails?.Taxes}] " +
                    $"Total=[{ticket.TicketDetails?.TotalFare}] " +
                    $"Currency=[{ticket.TicketDetails?.TotalCurrency}]");
            }

            Debug.WriteLine(
                $"BOOKING BEFORE FINAL FARE: " +
                $"Base=[{document.Booking.BaseFare}] " +
                $"Taxes=[{document.Booking.Taxes}] " +
                $"Total=[{document.Booking.TotalFare}] " +
                $"Currency=[{document.Booking.Currency}]");

            Debug.WriteLine("===== END FINAL BOOKING FARE DIAGNOSTIC =====");

            var fareTicket = document.Tickets
                .FirstOrDefault(t =>
                    t.TicketDetails != null &&
                    t.TicketDetails.TotalFare > 0);

            if (fareTicket?.TicketDetails != null)
            {
                var fareDetails = fareTicket.TicketDetails;

                document.Booking.BaseFare =
                    fareDetails.EquivalentFare > 0
                        ? fareDetails.EquivalentFare
                        : fareDetails.BaseFare;

                document.Booking.Taxes =
                    fareDetails.Taxes;

                document.Booking.TotalFare =
                    fareDetails.TotalFare;

                document.Booking.Currency =
                    !string.IsNullOrWhiteSpace(fareDetails.EquivalentCurrency)
                        ? fareDetails.EquivalentCurrency
                        : fareDetails.TotalCurrency;
            }

            document.Tickets.RemoveAll(t => t.Coupon == 0);

            document.Tickets.RemoveAll(t =>
                string.Equals(t.Status, "EXCH", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(t.Status, "EXCHANGED", StringComparison.OrdinalIgnoreCase));

            return document;
        }

        // Confirmed via a real PNR: the SDK's Passenger.Prefix can come
        // back empty while Passenger.FirstName carries the title embedded
        // at the end instead (e.g. FirstName="CHRISTINE MRS", Prefix="").
        // Detects and strips a trailing recognized title from FirstName
        // in that case, moving it into Title - only when Prefix/Title
        // itself was genuinely empty, so a real, correctly-split
        // Prefix/FirstName pair from the SDK is never second-guessed or
        // altered.
        private static readonly string[] KnownTitles =
        {
            "MR", "MRS", "MS", "MISS", "MSTR", "DR", "PROF", "REV", "SIR", "LADY"
        };

        private static (string FirstName, string Title) SplitEmbeddedTitle(
            string firstName, string prefix)
        {
            if (!string.IsNullOrWhiteSpace(prefix))
            {
                // Already correctly split by the SDK - leave it alone.
                return (firstName ?? "", prefix);
            }

            if (string.IsNullOrWhiteSpace(firstName))
                return (firstName ?? "", "");

            var words = firstName.Trim().Split(
                new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (words.Length < 2)
                return (firstName, "");

            var lastWord = words[words.Length - 1];

            if (KnownTitles.Contains(lastWord, StringComparer.OrdinalIgnoreCase))
            {
                var remainingFirstName = string.Join(
                    " ", words.Take(words.Length - 1));

                return (remainingFirstName, lastWord.ToUpperInvariant());
            }

            return (firstName, "");
        }

        private static string ExtractPassengerNameFromTeLines(
            IEnumerable<string> teLines)
        {
            if (teLines == null)
                return "";

            foreach (var line in teLines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var m = System.Text.RegularExpressions.Regex.Match(
                    line,
                    @"NAME:\s*(.+?)\s*$",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (m.Success)
                    return m.Groups[1].Value.Trim();
            }

            return "";
        }
        private static string ExtractTicketNumber(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            int couponIndex = text.IndexOf('C');

            if (couponIndex > 0)
                return text.Substring(0, couponIndex);

            return text;
        }

        private static BridgeTicket FindMatchingTicket(
            IEnumerable<BridgeTicket> tickets,
            int coupon)
        {
            if (tickets == null)
                return null;

            return tickets.FirstOrDefault(t => t.Coupon == coupon);
        }

        // Matches an SDK-derived coupon back to the correct document-level
        // ticket. Plain coupon-number matching breaks down for conjunction
        // tickets because coupon numbers restart at 1 on every physical
        // document - so "coupon 1" can mean two completely different
        // flights depending on which document it's printed on.
        //
        // conjunctionOwners (built by ConjunctionResolver from the raw *TE
        // text) tells us, for a given carrier/flight/route/coupon
        // combination, which physical document it actually belongs to. We
        // use that as the tiebreaker whenever more than one SDK candidate
        // shares the target's coupon number.
        private static BridgeTicket FindMatchingSdkTicket(
            List<BridgeTicket> sdkBridgeTickets,
            BridgeTicket targetTicket,
            List<ConjunctionCouponOwner> conjunctionOwners)
        {
            if (sdkBridgeTickets == null || targetTicket == null)
                return null;

            var candidates = sdkBridgeTickets
                .Where(t => t.Coupon == targetTicket.Coupon)
                .ToList();

            if (candidates.Count == 0)
                return null;

            // Only one candidate - no ambiguity, no need to consult the
            // conjunction owner map.
            if (candidates.Count == 1)
                return candidates[0];

            Debug.WriteLine("===== SDK CANDIDATES =====");

            foreach (var c in candidates)
            {
                Debug.WriteLine(
                    $"{c.TicketNumber} | " +
                    $"{c.Coupon} | " +
                    $"{c.Segment?.CarrierCode} | " +
                    $"{c.Segment?.FlightNumber} | " +
                    $"{c.Segment?.OriginAirport}-{c.Segment?.DestinationAirport}");
            }

            Debug.WriteLine("==========================");

            string targetTicketNumber =
                TicketIdentityResolver.NormalizeTicket(targetTicket.TicketNumber);

            Debug.WriteLine(
                $"DISAMBIGUATE: target={targetTicketNumber} coupon={targetTicket.Coupon} candidates={candidates.Count}");

            foreach (var candidate in candidates)
            {
                if (candidate.Segment == null)
                {
                    Debug.WriteLine("  candidate has NULL Segment - skipping");
                    continue;
                }

                var owner = ConjunctionResolver.FindOwner(
                    conjunctionOwners,
                    candidate.Segment.CarrierCode,
                    candidate.Segment.FlightNumber,
                    candidate.Segment.OriginAirport,
                    candidate.Segment.DestinationAirport,
                    candidate.Coupon);

                Debug.WriteLine(
                    $"  candidate {candidate.Segment.CarrierCode}{candidate.Segment.FlightNumber} " +
                    $"{candidate.Segment.OriginAirport}-{candidate.Segment.DestinationAirport} " +
                    $"-> owner={(owner == null ? "NULL" : owner.TicketNumber)}");

                if (owner == null)
                    continue;

                if (string.Equals(
                        TicketIdentityResolver.NormalizeTicket(owner.TicketNumber),
                        targetTicketNumber,
                        StringComparison.OrdinalIgnoreCase))
                {
                    Debug.WriteLine("  -> MATCHED");
                    return candidate;
                }
            }

            Debug.WriteLine("  -> NO MATCH, falling back to candidates[0]");

            // Fallback: couldn't confidently disambiguate. Return the first
            // candidate rather than nothing, so the itinerary still shows
            // something instead of a blank ticket - but this is the signal
            // to go check the raw *TE text if data still looks off for a
            // conjunction ticket.
            return candidates[0];
        }

        private static void ApplyCouponStatuses(
            List<BridgeTicket> matchingTickets,
            Dictionary<int, string> couponLookup,
            List<BridgeTicket> allTickets)
        {
            foreach (var coupon in couponLookup)
            {
                var ticket = FindMatchingTicket(
                    matchingTickets,
                    coupon.Key);

                if (ticket == null)
                {
                    var placeholder = FindMatchingTicket(
                        matchingTickets,
                        0);

                    if (placeholder != null)
                    {
                        placeholder.Coupon = coupon.Key;
                        placeholder.SegmentNumber = coupon.Key;
                        ticket = placeholder;
                    }
                }

                if (ticket == null)
                {
                    var template = matchingTickets.FirstOrDefault();

                    if (template == null)
                        continue;

                    ticket = new BridgeTicket
                    {
                        TicketNumber = template.TicketNumber,
                        PassengerName = template.PassengerName,
                        Airline = template.Airline,
                        SegmentNumber = coupon.Key,
                        Coupon = coupon.Key
                    };

                    allTickets.Add(ticket);
                }

                ticket.Status = TicketStatusMapper.Map(coupon.Value);
            }
        }

        private static void ApplyFareFromTeLines(
            IEnumerable<string> teLines,
            BridgeBooking booking)
        {
            if (teLines == null || booking == null)
                return;

            decimal baseFare = 0m;
            decimal taxes = 0m;
            decimal totalFare = 0m;
            string currency = "";

            foreach (var line in teLines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                // --------------------------------------------------------
                // FARE line
                //
                // Example:
                // FARE GBP   258.00 TAX 6.700GB TAX 6.500UB TAX 5.900XT
                //
                // We only extract the original fare here.
                // Taxes are extracted separately from the same line.
                // --------------------------------------------------------

                var fareMatch = System.Text.RegularExpressions.Regex.Match(
                    text,
                    @"^FARE\s+([A-Z]{3})\s+([0-9]+(?:\.[0-9]+)?)",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (fareMatch.Success)
                {
                    currency =
                        fareMatch.Groups[1].Value.ToUpperInvariant();

                    decimal.TryParse(
                        fareMatch.Groups[2].Value,
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out baseFare);

                    // Extract every TAX amount from this same FARE line.
                    var taxMatches =
                        System.Text.RegularExpressions.Regex.Matches(
                            text,
                            @"TAX\s+([0-9]+(?:\.[0-9]+)?)[A-Z]{2,3}",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    foreach (
                        System.Text.RegularExpressions.Match taxMatch
                        in taxMatches)
                    {
                        if (decimal.TryParse(
                            taxMatch.Groups[1].Value,
                            System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture,
                            out var tax))
                        {
                            taxes += tax;
                        }
                    }

                    continue;
                }

                // --------------------------------------------------------
                // TOTAL line
                //
                // Example:
                // TOTAL KWD 127.100
                // --------------------------------------------------------

                var totalMatch =
                    System.Text.RegularExpressions.Regex.Match(
                        text,
                        @"^TOTAL\s+([A-Z]{3})\s+([0-9]+(?:\.[0-9]+)?)",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (totalMatch.Success)
                {
                    currency =
                        totalMatch.Groups[1].Value.ToUpperInvariant();

                    decimal.TryParse(
                        totalMatch.Groups[2].Value,
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out totalFare);

                    continue;
                }

                // --------------------------------------------------------
                // EQUIV line
                //
                // Example:
                // EQUIV KWD 108.000
                //
                // This is the equivalent fare in the payment currency.
                // --------------------------------------------------------

                var equivMatch =
                    System.Text.RegularExpressions.Regex.Match(
                        text,
                        @"^EQUIV\s+([A-Z]{3})\s+([0-9]+(?:\.[0-9]+)?)",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (equivMatch.Success)
                {
                    currency =
                        equivMatch.Groups[1].Value.ToUpperInvariant();

                    if (decimal.TryParse(
                        equivMatch.Groups[2].Value,
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var equivalentFare))
                    {
                        baseFare = equivalentFare;
                    }
                }
            }

            booking.BaseFare = baseFare;
            booking.Taxes = taxes;
            booking.TotalFare = totalFare;
            booking.Currency = currency;
        }
    }
}