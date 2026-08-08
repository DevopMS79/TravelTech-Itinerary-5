using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using TravelTech.Smartpoint.Bridge.Models;

namespace TravelTech.Smartpoint.Bridge.Parsers
{
    // Parses the raw *FQ response for per-route, per-bag weight/size
    // allowance. ETicketRetrieval's BaggageInfos/BaggageFareQuoteInfos
    // collections don't carry this for piece-concept ("P") tickets, but
    // *FQ does (confirmed against a real ticket where those SDK
    // collections came back empty). Shape looks like:
    //
    //   KU KWINCE  2PC
    //      BAG 1 -  NO FEE       UPTO70LB/32KG AND UPTO62LI/158LCM
    //      BAG 2 -  NO FEE       UPTO70LB/32KG AND UPTO62LI/158LCM
    //      VIEWTRIP.TRAVELPORT.COM/BAGGAGEPOLICY/KU
    //
    //   KU CDGKWI  2PC
    //      ...
    //
    //   CARRY ON ALLOWANCE
    //   ...
    //
    // Only the section before "CARRY ON ALLOWANCE" is checked bag
    // allowance - carry-on gets its own header and isn't parsed here
    // (checked baggage is what mattered for this request; carry-on can be
    // added the same way later if needed).
    internal static class FqBaggageParser
    {
        // "KU KWINCE  2PC" -> carrier=KU, route=KWINCE, pieceCount=2
        private static readonly Regex RouteHeaderRegex = new Regex(
            @"^\s*([A-Z0-9]{2})\s+([A-Z]{3})([A-Z]{3})\s+(\d+)PC\s*$",
            RegexOptions.IgnoreCase);

        // "BAG 1 -  NO FEE       UPTO70LB/32KG AND UPTO62LI/158LCM"
        private static readonly Regex BagLineRegex = new Regex(
            @"^\s*BAG\s+(\d+)\s*-\s*(.+?)\s+UPTO(\d+)LB/(\d+)KG",
            RegexOptions.IgnoreCase);

        public static List<FqBaggageAllowance> Parse(IEnumerable<string> lines)
        {
            var results = new List<FqBaggageAllowance>();

            string currentCarrier = null;
            string currentOrigin = null;
            string currentDestination = null;
            int currentPieceCount = 0;

            foreach (var rawLine in lines)
            {
                var line = rawLine?.TrimEnd() ?? "";

                if (line.IndexOf(
                        "CARRY ON ALLOWANCE",
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    // Everything after this is carry-on, not checked
                    // baggage - stop here.
                    break;
                }

                var routeMatch = RouteHeaderRegex.Match(line);

                if (routeMatch.Success)
                {
                    currentCarrier = routeMatch.Groups[1].Value.ToUpperInvariant();
                    currentOrigin = routeMatch.Groups[2].Value.ToUpperInvariant();
                    currentDestination = routeMatch.Groups[3].Value.ToUpperInvariant();
                    currentPieceCount = int.Parse(routeMatch.Groups[4].Value);

                    Debug.WriteLine(
                        $"FQ BAGGAGE: route header {currentCarrier} " +
                        $"{currentOrigin}-{currentDestination} " +
                        $"{currentPieceCount}PC");

                    continue;
                }

                var bagMatch = BagLineRegex.Match(line);

                if (bagMatch.Success && currentCarrier != null)
                {
                    var allowance = new FqBaggageAllowance
                    {
                        CarrierCode = currentCarrier,
                        OriginAirport = currentOrigin,
                        DestinationAirport = currentDestination,
                        PieceCount = currentPieceCount,
                        BagNumber = int.Parse(bagMatch.Groups[1].Value),
                        WeightLb = int.Parse(bagMatch.Groups[3].Value),
                        WeightKg = int.Parse(bagMatch.Groups[4].Value)
                    };

                    Debug.WriteLine(
                        $"FQ BAGGAGE: {allowance.CarrierCode} " +
                        $"{allowance.OriginAirport}-{allowance.DestinationAirport} " +
                        $"Bag {allowance.BagNumber} = " +
                        $"{allowance.WeightKg}KG/{allowance.WeightLb}LB");

                    results.Add(allowance);
                }
            }

            return results;
        }
    }
}