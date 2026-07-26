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

                int couponIndex = ssr.Text.IndexOf('C');
                if (couponIndex >= 0 &&
                    couponIndex + 1 < ssr.Text.Length)
                {
                    int.TryParse(ssr.Text.Substring(couponIndex + 1), out coupon);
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

                        //Airline = ssr.Segment.Carrier.Code,
                        Airline = bookingFile.AirSegments.FirstOrDefault()?.Carrier.ToString() ?? "",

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

            try
            {
                hteLines = (ReadOnlyCollection<string>)bookingService.GetHteLines();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"HTE retrieval failed: {ex}");
                hteLines = new ReadOnlyCollection<string>(new List<string>());
            }

            var hteLookup = HteParser.Parse(hteLines);

            var couponLookup = HteCouponParser.Parse(hteLines);

            //foreach (var coupon in couponLookup)
            //{
            //    Debug.WriteLine(
            //        $"HTE COUPON => Coupon {coupon.Key} = {coupon.Value}");
            //}

            var teCommands = HteCommandParser.Parse(hteLines);

            bool hteIsDirectTicket =
                hteLines.Any(l =>
                    l.IndexOf("TKT:", StringComparison.OrdinalIgnoreCase) >= 0);

            //foreach (var te in teCommands)
            //{
            //    Debug.WriteLine("======================================");
            //    Debug.WriteLine("HTE COMMAND");
            //    Debug.WriteLine("Command    : " + te.Command);
            //    Debug.WriteLine("Passenger  : " + te.PassengerName);
            //    Debug.WriteLine("Ticket     : " + te.TicketNumber);
            //    Debug.WriteLine("======================================");
            //}

            if (!hteIsDirectTicket)
            {
                foreach (var te in teCommands)
                {
                    var teLines = bookingService.GetTeLines(te.Command);

                    var teCouponLookup = HteCouponParser.Parse(teLines);

                    //foreach (var coupon in teCouponLookup)
                    //{
                    //    Debug.WriteLine("======================================");
                    //    Debug.WriteLine("TICKET STATUS");
                    //    Debug.WriteLine("Ticket : " + te.TicketNumber);
                    //    Debug.WriteLine("Coupon : " + coupon.Key);
                    //    Debug.WriteLine("Status : " + coupon.Value);
                    //    Debug.WriteLine("======================================");
                    //}

                    var matchingTickets = document.Tickets
                        .Where(t => string.Equals(
                            t.TicketNumber,
                            te.TicketNumber,
                            StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    ApplyCouponStatuses(
                        matchingTickets,
                        teCouponLookup,
                        document.Tickets);
                }
            }

            if (hteIsDirectTicket)
            {
                var directCouponLookup = HteCouponParser.Parse(hteLines);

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
            }

            // --------------------------------------------------------
            // Existing Ticket Numbers in HTE
            // --------------------------------------------------------

            var existingTicketNumbers = new HashSet<string>(
                document.Tickets
                    .Where(t => !string.IsNullOrWhiteSpace(t.TicketNumber))
                    .Select(t => t.TicketNumber));

            //Debug.WriteLine("======================================");
            //Debug.WriteLine($"HTE Lines Count  : {hteLines.Count}");
            //Debug.WriteLine($"HTE Lookup Count : {hteLookup.Count}");
            //
            //foreach (var kv in hteLookup)
            //{
            //    Debug.WriteLine($"HTE LOOKUP => [{kv.Key}] = [{kv.Value}]");
            //}
            //
            //Debug.WriteLine("======================================");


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

                document.Tickets.Add(new BridgeTicket
                {
                    TicketNumber = passenger.TicketNumber,
                    PassengerName = $"{passenger.FirstName} {passenger.LastName}".Trim(),
                    Coupon = 0,
                    Airline = bookingFile.AirSegments.FirstOrDefault()?.Carrier.ToString() ?? "",
                    Status = "Issued"
                });

                existingTicketNumbers.Add(passenger.TicketNumber);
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