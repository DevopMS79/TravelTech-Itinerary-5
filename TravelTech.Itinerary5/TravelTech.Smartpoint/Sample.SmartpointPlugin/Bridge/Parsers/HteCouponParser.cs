using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using Travelport.TravelData.Air.Response;
using TravelTech.Smartpoint.Bridge.Mappers;
using TravelTech.Smartpoint.Bridge.Parsing;
using TravelTech.Smartpoint.Services;


namespace TravelTech.Smartpoint.Bridge.Parsers
{
    internal class HteCouponInfo
    {
        public int Coupon { get; set; }

        public string Status { get; set; } = "";

        public string Airline { get; set; } = "";

        public string FlightNumber { get; set; } = "";

        public string TicketNumber { get; set; } = "";

        public string OriginalIssue { get; set; } = "";

        public string ExchangedFor { get; set; } = "";

        public string RecordLocator { get; set; } = "";
    }

    internal static class HteCouponParser
    {
        public static Dictionary<int, string> Parse(IEnumerable<string> lines)
        {
            var coupons = new Dictionary<int, string>();

            foreach (var line in lines)
            {
                
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                string[] parts = text.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length < 2)
                    continue;

                // Coupon lines always start with a status followed by the carrier.
                // Examples:
                // OPEN KU ...
                // USED KU ...
                // VOID KU ...
                // EXCH KU ...
                string status = parts[0];
                                

                // Second token should normally be the airline code (KU, EK, QR, etc.)
                if (parts[1].Length < 2 || parts[1].Length > 3)
                {
                    Debug.WriteLine("SKIP AIRLINE : " + text);
                    continue;
                }

                int coupon;

                if (int.TryParse(parts[parts.Length - 1], out coupon))
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"FOUND COUPON {coupon} = {status}");

                    coupons[coupon] = status.ToUpperInvariant();
                }
            }

            return coupons;
        }

        public static List<HteCouponInfo> ParseDetailed(IEnumerable<string> lines)
        {
            var coupons = new List<HteCouponInfo>();

            string ticketNumber = "";
            string currentTicket = "";
            string ticketPrefix = "";

            string originalIssue = "";
            string exchangedFor = "";
            string recordLocator = "";

            foreach (var line in lines)
            {
                
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                string[] parts = text.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);



                if (text.StartsWith("TKT:", StringComparison.OrdinalIgnoreCase))
                {
                    // Conjunction ticket
                    var conjunction = Regex.Match(
                        text,
                        @"TKT:\s*(\d{3})\s*(\d{4})\s*(\d{6})-(\d+)",
                        RegexOptions.IgnoreCase);

                    if (conjunction.Success)
                    {
                        currentTicket =
                            conjunction.Groups[1].Value +
                            conjunction.Groups[2].Value +
                            conjunction.Groups[3].Value;

                        ticketPrefix = currentTicket;

                        ticketNumber =
                            currentTicket + "-" + conjunction.Groups[4].Value;

                        continue;
                    }

                    // Normal ticket
                    var normal = Regex.Match(
                        text,
                        @"TKT:\s*(\d{3})\s*(\d{4})\s*(\d{6})",
                        RegexOptions.IgnoreCase);

                    if (normal.Success)
                    {
                        currentTicket =
                            normal.Groups[1].Value +
                            normal.Groups[2].Value +
                            normal.Groups[3].Value;

                        ticketNumber = currentTicket;
                    }

                    continue;
                }

                var separator =
                    Regex.Match(text, @"-+\s*(\d+)\s*-+");

                if (separator.Success && !string.IsNullOrWhiteSpace(ticketPrefix))
                {
                    string suffix = separator.Groups[1].Value;

                    if (suffix.Length <= ticketPrefix.Length)
                    {
                        currentTicket =
                            ticketPrefix.Substring(
                                0,
                                ticketPrefix.Length - suffix.Length)
                            + suffix;
                    }

                    continue;
                }

                // CONJUNCTIVE TICKET MARKER
                // Example:
                // ----862----
                // Changes the active ticket from:
                // 1766908392861 -> 1766908392862
                if (text.StartsWith("----") && text.EndsWith("----"))
                {
                    string suffix = text.Trim('-');

                    if (suffix.Length == 3 && ticketNumber.Length >= 3)
                    {
                        ticketNumber =
                            ticketNumber.Substring(0, ticketNumber.Length - 3) +
                            suffix;

                        Debug.WriteLine("CONJUNCTIVE TICKET = " + ticketNumber);
                    }

                    continue;
                }

                // ORIGINAL ISSUE
                if (text.StartsWith("ORIGINAL ISSUE:", StringComparison.OrdinalIgnoreCase))
                {
                    originalIssue = text.Substring("ORIGINAL ISSUE:".Length).Trim();

                    foreach (var item in coupons)
                    {
                        if (item.TicketNumber == ticketNumber)
                            item.OriginalIssue = originalIssue;
                    }

                    continue;
                }

                if (text.StartsWith("ORIG", StringComparison.OrdinalIgnoreCase))
                {
                    int idx = text.IndexOf(':');

                    originalIssue = idx >= 0
                        ? text.Substring(idx + 1).Trim()
                        : text.Substring(4).Trim();

                    foreach (var item in coupons)
                    {
                        if (item.TicketNumber == ticketNumber)
                            item.OriginalIssue = originalIssue;
                    }

                    continue;
                }

                // EXCHANGED FOR
                if (text.StartsWith("EXCHANGED FOR:", StringComparison.OrdinalIgnoreCase))
                {
                    exchangedFor = text.Substring("EXCHANGED FOR:".Length).Trim();

                    foreach (var item in coupons)
                    {
                        
                        if (item.TicketNumber == ticketNumber)
                        {                            
                            item.ExchangedFor = exchangedFor;
                        }
                    }

                    continue;
                }

                if (text.StartsWith("EXCH:", StringComparison.OrdinalIgnoreCase))
                {
                    
                    int idx = text.IndexOf(':');

                    exchangedFor = idx >= 0
                        ? text.Substring(idx + 1).Trim()
                        : text.Substring(4).Trim();

                    foreach (var item in coupons)
                    {
                        if (item.TicketNumber == ticketNumber)
                            item.ExchangedFor = exchangedFor;
                    }

                    continue;
                }

                // RECORD LOCATOR
                if (text.StartsWith("RLOC", StringComparison.OrdinalIgnoreCase))
                {
                    recordLocator = text.Substring(4).Trim();

                    foreach (var item in coupons)
                    {
                        if (item.TicketNumber == ticketNumber)
                            item.RecordLocator = recordLocator;
                    }

                    continue;
                }

                // Need at least:
                // STATUS AIRLINE FLIGHT ... COUPON
                if (parts.Length < 4)
                {
                    Debug.WriteLine("SKIP <4 : " + text);
                    continue;
                }
                                               

                string status = parts[0].ToUpperInvariant();

                // Skip obvious non-coupon lines.
                // Any other first token is treated as a valid coupon status.
                if (status == "PSEUDO:" ||
                    status == "ORIGINAL" ||
                    status == "EXCHANGED" && parts.Length == 2 ||
                    status == "RLOC" ||
                    status == "NAME:" ||
                    status == "IATA:" ||
                    status == "ENDORSEMENTS:" ||
                    status == "FARE" ||
                    status == "FORM")
                {
                    continue;
                }

                string couponToken = parts[parts.Length - 1];
                                

                if (status == "EXCH")
                    status = "EXCHANGED";
                                
                // Second token MUST be a 2-3 letter airline code.
                // This ignores lines like:
                // PSEUDO: ... IATA: 42210486
                // ORIGINAL ISSUE:
                // EXCHANGED FOR:
                if (parts[1].Length < 2 || parts[1].Length > 3)
                    continue;

                string airline = parts[1].ToUpperInvariant();

                string flightNumber = parts[2];

                int coupon;

                if (!int.TryParse(parts[parts.Length - 1], out coupon))
                {
                    Debug.WriteLine("SKIP COUPON : " + text);
                    continue;
                }


                var validStatuses = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase)
                {
                    "OPEN",
                    "USED",
                    "ARPT",
                    "CKIN",
                    "LFTD",
                    "FLOWN",
                    "EXCH",
                    "EXCHANGED",
                    "VOID",
                    "RFND",
                    "REFUND",
                    "SUSP",
                    "PRNT",
                    "CTRL",
                    "CLSD",
                    "CHECKEDIN",
                    "BOARDED",
                    "NOSHOW",
                    "UNVL",
                    "OK"
                };

                if (validStatuses.Contains(status))
                {
                    // Skip duplicate coupon caused by automatic MD page.
                    if (coupons.Any(x =>
                        string.Equals(x.TicketNumber, ticketNumber, StringComparison.OrdinalIgnoreCase) &&
                        x.Coupon == coupon &&
                        string.Equals(x.Airline, airline, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(x.FlightNumber, flightNumber, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    Debug.WriteLine($"ADDING COUPON #{coupon} Ticket={ticketNumber}");

                    coupons.Add(new HteCouponInfo
                    {
                        Coupon = coupon,
                        Status = status,
                        Airline = airline,
                        FlightNumber = flightNumber,
                        TicketNumber = currentTicket,
                        OriginalIssue = originalIssue,
                        ExchangedFor = exchangedFor,
                        RecordLocator = recordLocator
                    });

                    //var sdk = new SdkTicketRetrievalService();
                    //sdk.GetTicket(ticketNumber);

                }

                if (coupons.Count == 0)
                {
                    Debug.WriteLine("NO COUPON ADDED");
                    continue;
                }
                                
            }

            var owners = ConjunctionResolver.Parse(lines);

            System.Diagnostics.Debug.WriteLine("");
            System.Diagnostics.Debug.WriteLine("========== CONJUNCTION OWNER MAP ==========");

            foreach (var owner in owners)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"{owner.TicketNumber} | {owner.CarrierCode} | CPN {owner.CouponNumber}");
            }

            System.Diagnostics.Debug.WriteLine("===========================================");

            Debug.WriteLine("PARSEDETAILED RETURN COUNT = " + coupons.Count);

            return coupons;
        }
    }
}