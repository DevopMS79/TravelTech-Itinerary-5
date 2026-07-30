using System.Collections.Generic;
using System.Diagnostics;
using TravelTech.Smartpoint.Bridge.Models;

namespace TravelTech.Smartpoint.Bridge.Parsers
{
    internal static class HsrParser
    {
        public static List<BridgeTicket> ParseDetailed(IEnumerable<string> lines)
        {
            var tickets = new List<BridgeTicket>();

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                if (!text.StartsWith("TKNE "))
                    continue;

                BridgeTicket ticket = new BridgeTicket();

                int cIndex = text.IndexOf('C');

                if (cIndex > 5)
                {
                    ticket.TicketNumber = text.Substring(5, cIndex - 5).Trim();

                    int slashIndex = text.IndexOf('/', cIndex);

                    if (slashIndex > cIndex + 1)
                    {
                        string couponText = text.Substring(cIndex + 1, slashIndex - cIndex - 1);

                        int coupon;

                        if (int.TryParse(couponText, out coupon))
                        {
                            ticket.Coupon = coupon;
                        }

                        string segmentText = text.Substring(slashIndex + 1);

                        int dashIndex = segmentText.IndexOf('-');

                        if (dashIndex > 0)
                        {
                            segmentText = segmentText.Substring(0, dashIndex);
                        }

                        int segment;

                        if (int.TryParse(segmentText.Trim(), out segment))
                        {
                            ticket.SegmentNumber = segment;
                        }
                    }
                }

                tickets.Add(ticket);

                Debug.WriteLine("HSR Ticket = " + ticket.TicketNumber);
            }

            return tickets;
        }
    }
}