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
using TravelTech.Smartpoint.Bridge.Services;
using TravelTech.Smartpoint.Services;

namespace TravelTech.Smartpoint.Bridge.Mappers
{
    public static class BridgeMapper
    {
        public static BridgeDocument Map(BookingFile bookingFile)
        {
            var document = new BridgeDocument();

                        

            var references = new ReferenceProvider();
                        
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

            Debug.WriteLine("================================");
            Debug.WriteLine("FiledFares Count = " + bookingFile.FiledFares.Count);

            int fareIndex = 0;

            foreach (var fare in bookingFile.FiledFares)
            {
                fareIndex++;

                Debug.WriteLine($"Fare #{fareIndex}");

                foreach (var info in fare.AdditionalPassengerInformation)
                {
                    Debug.WriteLine(
                        $"Passenger={info.Passenger?.LastName}/{info.Passenger?.FirstName} Ticket=[{info.TicketNumber}]");
                }
            }

            Debug.WriteLine("================================");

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
                            $"{info.Passenger.FirstName} {info.Passenger.LastName}".Trim(),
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
                    Debug.WriteLine("================================");
                    Debug.WriteLine("TKNE SSR FOUND");
                    Debug.WriteLine("Text       : " + ssr.Text);
                    Debug.WriteLine("StatusCode : " + ssr.StatusCode);
                    Debug.WriteLine("================================");

                    document.Tickets.Add(new BridgeTicket
                    {
                        TicketNumber = ticketNumber,
                        PassengerName =
                            $"{passenger.FirstName} {passenger.LastName}".Trim(),

                        Coupon = coupon,

                        SegmentNumber = ssr.Segment.SegmentNumber,

                        Airline = ssr.Segment?.Carrier?.ToString() ?? "",
                        
                        Status = ssr.StatusCode
                    });

                    var carrier = ssr.Segment.Carrier;
                    
                }
            }

            // --------------------------------------------------------
            // HTE Lookup
            // --------------------------------------------------------

            var bookingService = new BookingService();

            ReadOnlyCollection<string> hteLines = null;

            var sw = Stopwatch.StartNew();

            try
            {
                hteLines = (ReadOnlyCollection<string>)bookingService.GetHteLines();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"HTE retrieval failed: {ex}");
                hteLines = new ReadOnlyCollection<string>(new List<string>());
            }
            finally
            {
                sw.Stop();
                MessageBox.Show($"HTE retrieval took {sw.ElapsedMilliseconds} ms");
            }

            var hteLookup = HteParser.Parse(hteLines);

            var couponLookup = HteCouponParser.Parse(hteLines);
            
            var teCommands = HteCommandParser.Parse(hteLines);

            bool hteIsDirectTicket =
                hteLines.Any(l =>
                    l.IndexOf("TKT:", StringComparison.OrdinalIgnoreCase) >= 0);


            if (!hteIsDirectTicket)
            {
                Debug.WriteLine("======================================");
                Debug.WriteLine("TOTAL TE COMMANDS : " + teCommands.Count);
                Debug.WriteLine("======================================");

                int loop = 0;

                // Build identities once
                var identities = TicketIdentityResolver.Build(document.Tickets);

                foreach (var te in teCommands)
                {
                    loop++;

                    Debug.WriteLine("======================================");
                    Debug.WriteLine($"LOOP #{loop}");
                    Debug.WriteLine("EXECUTING : " + te.Command);
                    Debug.WriteLine("TICKET    : " + te.TicketNumber);
                    Debug.WriteLine("======================================");

                    ReadOnlyCollection<string> teLines;

                    try
                    {
                        var teTimer = Stopwatch.StartNew();

                        teLines = (ReadOnlyCollection<string>)bookingService.GetTeLines(te.Command);

                        teTimer.Stop();

                        MessageBox.Show(
                            $"Command: {te.Command}\n\nTime: {teTimer.ElapsedMilliseconds} ms");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"FAILED EXECUTING {te.Command}");
                        Debug.WriteLine(ex.ToString());
                        continue;
                    }

                    Debug.WriteLine("======================================");
                    Debug.WriteLine($"RAW RESPONSE FOR {te.Command}");
                    Debug.WriteLine("======================================");

                    foreach (var line in teLines)
                        Debug.WriteLine("TE> [" + line + "]");

                    var teCouponLookup = HteCouponParser.Parse(teLines);
                    var teCouponDetails = HteCouponParser.ParseDetailed(teLines);

                    var htdTickets = HtdParser.ParseDetailed(teLines);
                    Debug.WriteLine("HTD Tickets Parsed = " + htdTickets.Count);

                    var hsrTickets = HsrParser.ParseDetailed(teLines);
                    Debug.WriteLine("HSR Tickets Parsed = " + hsrTickets.Count);

                    var referenceTickets = ReferenceDataEngine.Build(htdTickets, hsrTickets, teCouponDetails);



                    Debug.WriteLine("======================================");
                    Debug.WriteLine("REFERENCE DATA ENGINE");
                    Debug.WriteLine("Tickets : " + referenceTickets.Count);

                    foreach (var ticket in referenceTickets)
                    {
                        Debug.WriteLine(
                            $"{ticket.TicketNumber} | " +
                            $"C{ticket.Coupon} | " +
                            $"Seg {ticket.SegmentNumber} | " +
                            $"Status={ticket.Status} | " +
                            $"Orig={ticket.OriginalIssue} | " +
                            $"Exch={ticket.ExchangedFor}");
                    }

                    Debug.WriteLine("======================================");

                    Debug.WriteLine("<<<<<<<<<<<< BRIDGE MAPPER V2 >>>>>>>>>>>>");
                    Debug.WriteLine("======================================");
                    Debug.WriteLine("TE COMMAND : " + te.Command);
                    Debug.WriteLine("Ticket     : " + te.TicketNumber);
                    Debug.WriteLine("Ticket     : " + te.TicketNumber);
                    Debug.WriteLine("Coupons Found : " + teCouponLookup.Count);

                    foreach (var kv in teCouponLookup)
                    {
                        Debug.WriteLine($"Coupon {kv.Key} = {kv.Value}");
                    }

                    Debug.WriteLine("======================================");


                    string teBaseTicket = te.TicketNumber;

                    int dash = teBaseTicket.IndexOf('-');
                    if (dash > 0)
                    {
                        teBaseTicket = teBaseTicket.Substring(0, dash);
                    }

                    // Build identities once
                    //var identities = TicketIdentityResolver.Build(document.Tickets);

                    // Locate the identity that owns this HTE ticket

                    var normalizedTicket = TicketIdentityResolver.NormalizeTicket(te.TicketNumber);

                    Debug.WriteLine("IDENTITIES:");
                    foreach (var i in identities)
                    {
                        Debug.WriteLine(
                            $"{i.FiledFareTicket} => {string.Join(", ", i.BaseTickets)}");
                    }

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
                    }

                    foreach (var detail in teCouponDetails)
                    {
                        Debug.WriteLine(
                        $"DETAIL -> Ticket={detail.TicketNumber}, Coupon={detail.Coupon}, " +
                        $"ExchangedFor=[{detail.ExchangedFor}], Original=[{detail.OriginalIssue}]");

                        if (identity == null)
                            break;

                        if (!string.IsNullOrWhiteSpace(detail.ExchangedFor))
                            identity.BaseTickets.Add(TicketIdentityResolver.NormalizeTicket(detail.ExchangedFor));

                        if (!string.IsNullOrWhiteSpace(detail.OriginalIssue))
                            identity.BaseTickets.Add(TicketIdentityResolver.NormalizeTicket(detail.OriginalIssue));
                    }


                    // Resolve all bridge tickets belonging to this identity
                    var matchingTickets = document.Tickets
                        .Where(t => identity != null &&
                                    TicketIdentityResolver.Matches(identity, t.TicketNumber))
                        .ToList();

                    Debug.WriteLine("===== DOCUMENT TICKETS =====");

                    foreach (var t in document.Tickets)
                    {
                        Debug.WriteLine(
                            $"DOC -> Ticket=[{t.TicketNumber}] Length={t.TicketNumber?.Length} Coupon={t.Coupon}");
                    }

                    Debug.WriteLine(
                        $"TE  -> Ticket=[{te.TicketNumber}] Length={te.TicketNumber?.Length}");

                    Debug.WriteLine("Matching tickets: " + matchingTickets.Count);

                    ApplyCouponStatuses(
                        matchingTickets,
                        teCouponLookup,
                        document.Tickets);

                    foreach (var detail in teCouponDetails)
                    {
                        Debug.WriteLine(
                            $"DETAIL -> Ticket={detail.TicketNumber}, Coupon={detail.Coupon}, " +
                            $"ExchangedFor=[{detail.ExchangedFor}], Original=[{detail.OriginalIssue}]");

                        foreach (var ticket in matchingTickets.Where(t => t.Coupon == detail.Coupon))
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
            }

            if (hteIsDirectTicket)
            {
                var directCouponLookup = HteCouponParser.Parse(hteLines);
                var directCouponDetails = HteCouponParser.ParseDetailed(hteLines);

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

                var matchingTickets = document.Tickets
                    .Where(t => string.Equals(
                        t.TicketNumber,
                        ticketNumber,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (!matchingTickets.Any())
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

                ApplyCouponStatuses(
                    matchingTickets,
                    directCouponLookup,
                    document.Tickets);

                foreach (var detail in directCouponDetails)
                {
                    var ticket = matchingTickets.FirstOrDefault(t => t.Coupon == detail.Coupon);

                    if (ticket == null)
                        continue;

                    ticket.OriginalIssue = detail.OriginalIssue;
                    ticket.ExchangedFor = detail.ExchangedFor;
                    ticket.RecordLocator = detail.RecordLocator;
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

                System.Diagnostics.Debug.WriteLine(
                    $"BOOKING KEY => [{hteKey}] ({passenger.LastName}/{passenger.FirstName})");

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

                var bridgePassenger = new BridgePassenger
                {
                    Title = passenger.Prefix ?? "",
                    FirstName = passenger.FirstName,
                    MiddleName = passenger.MiddleName ?? "",
                    LastName = passenger.LastName,
                    PassengerType = passenger.PassengerType.ToString(),
                    TicketNumber = ticketNumber,
                    Email = ""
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
                    PassengerName = $"{passenger.FirstName} {passenger.LastName}".Trim(),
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

                    ApplyCouponStatuses(
                        new List<BridgeTicket> { ticket },
                        teCouponLookup,
                        document.Tickets);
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
                
                var aircraft = references.GetAircraft(segment.EquipmentType?.ToString());
                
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
                        Status = segment.SegmentStatusCode,

                        Aircraft = aircraft?.Name ?? segment.EquipmentType?.ToString() ?? "",

                        FromAirport = segment.Origin.ToString(),
                        FromAirportName = fromAirport?.AirportName ?? "",
                        FromCity = fromAirport?.CityName ?? "",
                        FromCountry = fromAirport?.CountryName ?? "",

                        ToAirport = segment.Destination.ToString(),
                        ToAirportName = toAirport?.AirportName ?? "",
                        ToCity = toAirport?.CityName ?? "",
                        ToCountry = toAirport?.CountryName ?? "",

                        DepartureTerminal = segment.OriginTerminal ?? "",
                        ArrivalTerminal = segment.DestinationTerminal ?? "",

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

            
            foreach (var ssr in bookingFile.ManualSsrs)
            {                
                document.Services.Add(
                    new BridgeService
                    {
                        Code = ssr.Code ?? "",

                        Status = ssr.StatusCode ?? "",

                        VendorCode = ssr.VendorCode ?? "",

                        PassengerName =
                            $"{ssr.TextFirstName} {ssr.TextLastName}".Trim(),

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

            document.Tickets.RemoveAll(t => t.Coupon == 0);

            return document;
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

        private static void ApplyCouponStatuses(
            List<BridgeTicket> matchingTickets,
            Dictionary<int, string> couponLookup,
            List<BridgeTicket> allTickets)
        {
            foreach (var coupon in couponLookup)
            {
                var ticket = matchingTickets
                    .FirstOrDefault(t => t.Coupon == coupon.Key);

                if (ticket == null)
                {
                    var placeholder = matchingTickets.FirstOrDefault(t => t.Coupon == 0);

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


    }
}