using System;
using System.Collections.Generic;
using System.Linq;
using TravelTech.Smartpoint.Bridge.Models;

namespace TravelTech.Smartpoint.Services
{
    internal class TicketIdentity
    {
        public string FiledFareTicket { get; set; } = "";

        public HashSet<string> HteTickets { get; }
            = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public HashSet<string> BaseTickets { get; }
            = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public HashSet<int> Coupons { get; }
            = new HashSet<int>();
    }

    internal static class TicketIdentityResolver
    {
        public static List<TicketIdentity> Build(
            IEnumerable<BridgeTicket> tickets)
        {
            var identities = new List<TicketIdentity>();

            foreach (var group in tickets.GroupBy(t => t.TicketNumber))
            {
                var identity = new TicketIdentity
                {
                    FiledFareTicket = group.Key
                };

                identity.BaseTickets.Add(group.Key);

                foreach (var coupon in group)
                    identity.Coupons.Add(coupon.Coupon);

                identities.Add(identity);
            }

            return identities;
        }

        public static TicketIdentity FindByBaseTicket(
            List<TicketIdentity> identities,
            string ticket)
        {
            return identities.FirstOrDefault(i =>
                i.BaseTickets.Contains(ticket));
        }

        public static string NormalizeTicket(string ticket)
        {
            if (string.IsNullOrWhiteSpace(ticket))
                return "";

            var dash = ticket.IndexOf('-');

            if (dash > 0)
                return ticket.Substring(0, dash);

            return ticket;
        }

        public static void AddHteTicket(
            TicketIdentity identity,
            string hteTicket)
        {
            if (identity == null)
                return;

            identity.HteTickets.Add(hteTicket);

            identity.BaseTickets.Add(
                NormalizeTicket(hteTicket));
        }

        public static bool Matches(
            TicketIdentity identity,
            string ticket)
        {
            if (identity == null)
                return false;

            var normalized = NormalizeTicket(ticket);

            return identity.BaseTickets.Contains(normalized);
        }
    }
}