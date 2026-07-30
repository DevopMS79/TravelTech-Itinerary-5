using System.Collections.Generic;
using TravelTech.Smartpoint.Bridge.Models;
using TravelTech.Smartpoint.Bridge.Parsers;

namespace TravelTech.Smartpoint.Bridge.Services
{
    internal static class ReferenceDataEngine
    {
        public static List<BridgeTicket> Build(
            IEnumerable<BridgeTicket> htdTickets,
            IEnumerable<BridgeTicket> hsrTickets,
            IEnumerable<HteCouponInfo> hteCoupons)
        {
            var tickets = new List<BridgeTicket>();

            if (htdTickets != null)
            {
                tickets.AddRange(htdTickets);
            }

            if (hsrTickets != null)
            {
                foreach (var hsr in hsrTickets)
                {
                    BridgeTicket match = tickets.Find(t => t.TicketNumber == hsr.TicketNumber);

                    if (match == null)
                        continue;

                    match.Coupon = hsr.Coupon;
                    match.SegmentNumber = hsr.SegmentNumber;
                }
            }

            if (hteCoupons != null)
            {
                foreach (var hte in hteCoupons)
                {
                    BridgeTicket match = tickets.Find(t =>
                        t.TicketNumber == hte.TicketNumber &&
                        t.Coupon == hte.Coupon);

                    if (match == null)
                        continue;

                    match.Status = hte.Status;
                }
            }


            return tickets;
        }
    }
}