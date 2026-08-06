using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TravelTech.Smartpoint.Bridge.Models;

namespace TravelTech.Smartpoint.Bridge.Parsing
{
    internal static class ConjunctionResolver
    {
        public static List<ConjunctionCouponOwner> Parse(
            IEnumerable<string> lines)
        {
            var result = new List<ConjunctionCouponOwner>();

            if (lines == null)
                return result;

            string currentTicket = "";
            string ticketPrefix = "";

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                //
                // TKT: 176 6908 392861-862
                //
                if (text.StartsWith("TKT:", StringComparison.OrdinalIgnoreCase))
                {
                    var m = Regex.Match(
                        text,
                        @"TKT:\s*(\d{3})\s*(\d{4})\s*(\d{6})(?:-(\d+))?",
                        RegexOptions.IgnoreCase);

                    if (m.Success)
                    {
                        currentTicket =
                            m.Groups[1].Value +
                            m.Groups[2].Value +
                            m.Groups[3].Value;

                        // Store the complete first ticket.
                        // Example:
                        // 1766908614801
                        ticketPrefix = currentTicket;
                    }

                    continue;
                }

                //
                // ----000----
                //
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

                string[] parts =
                    text.Split(
                        new[] { ' ' },
                        StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length < 3)
                    continue;

                string status = parts[0].ToUpperInvariant();

                switch (status)
                {
                    case "OPEN":
                    case "USED":
                    case "EXCH":
                    case "VOID":
                    case "ARPT":
                    case "RFND":
                    case "REFUND":
                        break;

                    default:
                        continue;
                }

                int coupon;

                if (!int.TryParse(parts[parts.Length - 1], out coupon))
                    continue;

                string carrier = parts[1];

                int flightNumber = 0;

                if (parts.Length > 2)
                    int.TryParse(parts[2], out flightNumber);

                string origin = "";
                string destination = "";

                if (parts.Length > 5)
                {
                    string route = parts[5];

                    if (route.Length >= 6)
                    {
                        origin = route.Substring(0, 3);
                        destination = route.Substring(route.Length - 3);
                    }
                }

                bool exists = result.Any(x =>
                    string.Equals(x.TicketNumber, currentTicket, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(x.CarrierCode, carrier, StringComparison.OrdinalIgnoreCase) &&
                    x.CouponNumber == coupon &&
                    x.FlightNumber == flightNumber &&
                    string.Equals(x.OriginAirport, origin, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(x.DestinationAirport, destination, StringComparison.OrdinalIgnoreCase));

                if (!exists)
                {
                    result.Add(
                        new ConjunctionCouponOwner
                        {
                            TicketNumber = currentTicket,
                            CarrierCode = carrier,
                            CouponNumber = coupon,
                            FlightNumber = flightNumber,
                            OriginAirport = origin,
                            DestinationAirport = destination
                        });
                }
            }
            

            return result;
        }

        public static ConjunctionCouponOwner FindOwner(
            IEnumerable<ConjunctionCouponOwner> owners,
            string carrierCode,
            int flightNumber,
            string originAirport,
            string destinationAirport,
            int couponNumber)
        {
            if (owners == null)
                return null;

            foreach (var owner in owners)
            {
                if (!string.Equals(
                        owner.CarrierCode,
                        carrierCode,
                        StringComparison.OrdinalIgnoreCase))
                    continue;

                if (owner.FlightNumber != flightNumber)
                    continue;

                if (!string.Equals(
                        owner.OriginAirport,
                        originAirport,
                        StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!string.Equals(
                        owner.DestinationAirport,
                        destinationAirport,
                        StringComparison.OrdinalIgnoreCase))
                    continue;

                if (owner.CouponNumber != couponNumber)
                    continue;

                return owner;
            }

            return null;
        }

    }
}