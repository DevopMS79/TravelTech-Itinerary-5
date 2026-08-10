using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using TravelTech.Smartpoint.Bridge.Models;

namespace TravelTech.Smartpoint.Bridge.Parsers
{
    // Parses the raw *SD response for per-coupon seat assignments. Shape:
    //
    //   ** SEAT DATA **
    //    1. KU 0183 J  22AUG KWINCE
    //      1. ALMESHARI/JAMAL+  HK  2A          N          AIR
    //    3. KU 0168 C  01OCT CDGKWI
    //      1. ALMESHARI/JAMAL+  HK  2K          N          AIR
    //
    // The segment number (1., 3.) at the outer indent level matches
    // BridgeTicket.Coupon directly - same numbering used everywhere else
    // in this codebase. The inner indented line is per-passenger (1., 2.,
    // etc. matching passenger order in the PNR), with the seat number as
    // the 4th field.
    internal static class SdSeatParser
    {
        // " 1. KU 0183 J  22AUG KWINCE" -> segment=1, carrier=KU
        private static readonly Regex SegmentHeaderRegex = new Regex(
            @"^\s*(\d+)\.\s+([A-Z0-9]{2})\s+(\d+)\s+[A-Z]\s+\d{2}[A-Z]{3}\s+[A-Z]{3}([A-Z]{3})\s*$",
            RegexOptions.IgnoreCase);

        // "   1. ALMESHARI/JAMAL+  HK  2A          N          AIR"
        // "      1. BOODAI/TAMARA MS   HK   1A        N         AIR"
        // The name field's internal separator (surname/firstname title,
        // e.g. "BOODAI/TAMARA MS") is always a single space in the raw
        // fixed-width output, while the boundary between the name field
        // and the next column (status) is always 2+ spaces for column
        // alignment. Matching on that structural difference - rather than
        // restricting which characters a name can contain - means this
        // survives name formats we haven't seen yet (with or without a
        // trailing title), instead of needing a fix every time a new
        // carrier's *SD output has a slightly different name shape.
        private static readonly Regex PassengerSeatRegex = new Regex(
            @"^\s*(\d+)\.\s+(.+?)\s{2,}([A-Z]{2})\s+(\d+[A-Z])\s+\S+\s+\S+\s*$",
            RegexOptions.IgnoreCase);

        public static List<SdSeatAssignment> Parse(IEnumerable<string> lines)
        {
            var results = new List<SdSeatAssignment>();
            var unmatchedIndentedLines = new List<string>();

            int currentSegmentNumber = 0;
            int segmentHeaderCount = 0;

            foreach (var rawLine in lines)
            {
                var line = rawLine?.TrimEnd() ?? "";

                var segmentMatch = SegmentHeaderRegex.Match(line);

                if (segmentMatch.Success)
                {
                    currentSegmentNumber = int.Parse(segmentMatch.Groups[1].Value);
                    segmentHeaderCount++;

                    Debug.WriteLine(
                        $"SD SEAT: segment header {currentSegmentNumber} " +
                        $"{segmentMatch.Groups[2].Value}{segmentMatch.Groups[3].Value}");

                    continue;
                }

                var passengerMatch = PassengerSeatRegex.Match(line);

                if (passengerMatch.Success && currentSegmentNumber > 0)
                {
                    // "ALMESHARI/JAMAL+" - trailing "+" is a Smartpoint
                    // truncation marker, not part of the name. Strip it so
                    // this matches cleanly against ticket.PassengerName
                    // later. Also trim in case the lazy name match picked
                    // up any trailing whitespace before the 2+ space
                    // field boundary.
                    var passengerName = passengerMatch.Groups[2].Value.Trim().TrimEnd('+');

                    var assignment = new SdSeatAssignment
                    {
                        SegmentNumber = currentSegmentNumber,
                        PassengerNumber = int.Parse(passengerMatch.Groups[1].Value),
                        PassengerName = passengerName,
                        Status = passengerMatch.Groups[3].Value.ToUpperInvariant(),
                        SeatNumber = passengerMatch.Groups[4].Value.ToUpperInvariant()
                    };

                    Debug.WriteLine(
                        $"SD SEAT: segment={assignment.SegmentNumber} " +
                        $"passenger#={assignment.PassengerNumber} " +
                        $"name=[{assignment.PassengerName}] " +
                        $"seat={assignment.SeatNumber}");

                    results.Add(assignment);
                }
                else if (currentSegmentNumber > 0 &&
                         Regex.IsMatch(line, @"^\s*\d+\.\s+\S"))
                {
                    // Looks like it was meant to be a passenger seat line
                    // (starts with "N." inside a segment block) but didn't
                    // match our pattern - this is exactly the shape of bug
                    // that caused seat data to silently go missing before.
                    // Surface it loudly instead of failing silently again.
                    unmatchedIndentedLines.Add(line);
                }
            }

            if (segmentHeaderCount > 0 && unmatchedIndentedLines.Count > 0)
            {
                Debug.WriteLine(
                    $"SD SEAT WARNING: {segmentHeaderCount} segment header(s) found " +
                    $"but {unmatchedIndentedLines.Count} passenger line(s) didn't match " +
                    "the expected format - *SD output shape may have changed for this " +
                    "carrier/host. Unmatched line(s):");

                foreach (var unmatched in unmatchedIndentedLines)
                {
                    Debug.WriteLine($"  [{unmatched}]");
                }
            }

            return results;
        }
    }
}