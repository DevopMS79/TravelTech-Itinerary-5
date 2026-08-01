using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Travelport.TravelData.Air.Response;
using TravelTech.Smartpoint.Bridge.Mappers;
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
                    int idx = text.IndexOf("NAME:", StringComparison.OrdinalIgnoreCase);

                    if (idx > 4)
                        ticketNumber = text.Substring(4, idx - 4).Replace(" ", "").Trim();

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
                                

                if (status == "USED" ||
                    status == "OPEN" ||
                    status == "ARPT" ||
                    status == "EXCH" ||
                    status == "EXCHANGED")
                {

                    Debug.WriteLine($"ADDING COUPON #{coupon} Ticket={ticketNumber}");

                    coupons.Add(new HteCouponInfo
                    {
                        Coupon = coupon,
                        Status = status,
                        Airline = airline,
                        FlightNumber = flightNumber,
                        TicketNumber = ticketNumber,
                        OriginalIssue = originalIssue,
                        ExchangedFor = exchangedFor,
                        RecordLocator = recordLocator
                    });

                    var sdk = new SdkTicketRetrievalService();
                    sdk.GetTicket(ticketNumber);

                }

                if (coupons.Count == 0)
                {
                    Debug.WriteLine("NO COUPON ADDED");
                    continue;
                }
                                
            }

            Debug.WriteLine("PARSEDETAILED RETURN COUNT = " + coupons.Count);

            return coupons;
        }
    }
}