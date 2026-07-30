using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TravelTech.Smartpoint.Services;
using TravelTech.Smartpoint.Bridge.Mappers;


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
                System.Diagnostics.Debug.WriteLine("HTE PARSER => [" + line + "]");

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

                System.Diagnostics.Debug.WriteLine("STATUS = " + status);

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
                System.Diagnostics.Debug.WriteLine("HTE DETAIL PARSER => [" + line + "]");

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
                        System.Diagnostics.Debug.WriteLine(
                            $"COMPARE [{item.TicketNumber}] vs [{ticketNumber}]");

                        if (item.TicketNumber == ticketNumber)
                        {
                            System.Diagnostics.Debug.WriteLine("MATCH FOUND");

                            item.ExchangedFor = exchangedFor;
                        }
                    }

                    continue;
                }

                if (text.StartsWith("EXCH:", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.WriteLine("***** EXCH BLOCK *****");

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


                Debug.WriteLine("REACHED STATUS LINE");

                string status = parts[0].ToUpperInvariant();

                string couponToken = parts[parts.Length - 1];

                Debug.WriteLine($"STATUS=[{status}] Airline=[{parts[1]}] Flight=[{parts[2]}] Coupon=[{couponToken}]");

                Debug.WriteLine("RAW STATUS=[" + parts[0] + "]");
                Debug.WriteLine("STATUS LEN=" + parts[0].Length);

                if (status == "EXCH")
                    status = "EXCHANGED";

                Debug.WriteLine("FINAL STATUS=[" + status + "]");

                Debug.WriteLine(
                    $"CHECK => Status=[{status}] Airline=[{parts[1]}] Flight=[{parts[2]}] CouponToken=[{parts[parts.Length - 1]}] Ticket=[{ticketNumber}]");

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

                Debug.WriteLine("STATUS BEFORE ADD = [" + status + "]");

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

                    string sdkTicketNumber = ticketNumber;

                    int dashIndex = sdkTicketNumber.IndexOf('-');
                    if (dashIndex > 0)
                    {
                        sdkTicketNumber = sdkTicketNumber.Substring(0, dashIndex);
                    }



                    var sdkResponse = sdk.GetTicket(sdkTicketNumber);

                    if (sdkResponse.ExchangeTickets == null)
                    {
                        Debug.WriteLine("SDK ExchangeTickets = NULL");
                    }
                    else
                    {
                        Debug.WriteLine("SDK ExchangeTickets Count = " + sdkResponse.ExchangeTickets.Count);

                        int index = 1;

                        foreach (Travelport.TravelData.ExchangeTicket exchangeTicket in sdkResponse.ExchangeTickets)
                        {
                            Debug.WriteLine("");
                            Debug.WriteLine("===== SDK ExchangeTicket #" + index + " =====");
                            Debug.WriteLine("OriginalTicketNumber    = " + exchangeTicket.OriginalTicketNumber);
                            Debug.WriteLine("ConjunctiveTicketSuffix = " + exchangeTicket.ConjunctiveTicketSuffix);
                            Debug.WriteLine("ResidualAmount          = " + exchangeTicket.ResidualAmount);
                            Debug.WriteLine("ResidualCurrency        = " + exchangeTicket.ResidualCurrency);
                            Debug.WriteLine("================================");

                            index++;
                        }
                    }

                    if (sdkResponse == null)
                    {
                        Debug.WriteLine("SDK RESPONSE = NULL");
                    }
                    else
                    {
                        Debug.WriteLine("===== SDK RESPONSE TYPE INSPECTION =====");

                        var type = sdkResponse.GetType();

                        foreach (var prop in type.GetProperties())
                        {
                            object value = null;

                            try
                            {
                                value = prop.GetValue(sdkResponse, null);
                            }
                            catch
                            {
                            }

                            Debug.WriteLine(
                                prop.Name + " = " +
                                (value == null ? "<null>" : value.GetType().FullName));
                        }

                        Debug.WriteLine("=======================================");
                    }

                    if (sdkResponse != null)
                    {
                        var mapper = new SdkTicketMapper();

                        var sdkCoupons = mapper.Map(sdkResponse);

                        Debug.WriteLine(
                            $"SDK returned {sdkCoupons.Count} mapped coupon(s) for Ticket {ticketNumber}");
                    }

                    Debug.WriteLine($"COUNT={coupons.Count}");
                }

                if (coupons.Count == 0)
                {
                    Debug.WriteLine("NO COUPON ADDED");
                    continue;
                }

                var info = coupons[coupons.Count - 1];

                System.Diagnostics.Debug.WriteLine(
                    $"TE RELATION => Ticket={info.TicketNumber}, Original={info.OriginalIssue}, " +
                    $"ExchangedFor={info.ExchangedFor}, RLOC={info.RecordLocator}, Coupon={info.Coupon}");
            }

            Debug.WriteLine("PARSEDETAILED RETURN COUNT = " + coupons.Count);

            return coupons;
        }
    }
}