using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace TravelTech.Smartpoint.Bridge.Parsers
{
    internal static class HteParser
    {
        public static Dictionary<string, string> Parse(IEnumerable<string> lines)
        {
            var lookup = new Dictionary<string, string>();

            string pendingTicket = null;
            string pendingPassenger = null;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                // --------------------------------------------------
                // MULTI PASSENGER FORMAT
                // >*TE001 LAST/FIRST 2293006400286
                // --------------------------------------------------

                if (text.StartsWith(">*TE"))
                {
                    int firstSpace = text.IndexOf(' ');

                    if (firstSpace < 0)
                        continue;

                    text = text.Substring(firstSpace).Trim();

                    int lastSpace = text.LastIndexOf(' ');

                    if (lastSpace < 0)
                        continue;

                    string passenger = text.Substring(0, lastSpace).Trim();
                    string ticket = text.Substring(lastSpace + 1).Trim();

                    string key = NormalizeHtePassenger(passenger);

                    lookup[key] = ticket;

                    //Debug.WriteLine($"HTE PARSED (MULTI) => [{key}] = [{ticket}]");

                    continue;
                }

                // --------------------------------------------------
                // SINGLE PASSENGER FORMAT
                // TKT: 229 3006 400286 NAME: LAST/FIRST
                // --------------------------------------------------

                if (text.StartsWith("TKT:", StringComparison.OrdinalIgnoreCase))
                {
                    int nameIndex = text.IndexOf("NAME:", StringComparison.OrdinalIgnoreCase);

                    if (nameIndex > 0)
                    {
                        pendingTicket = text
                            .Substring(4, nameIndex - 4)
                            .Replace(" ", "")
                            .Trim();

                        pendingPassenger = text
                            .Substring(nameIndex + 5)
                            .Trim();

                        string key = NormalizeHtePassenger(pendingPassenger);

                        lookup[key] = pendingTicket;

                        //Debug.WriteLine($"HTE PARSED (SINGLE) => [{key}] = [{pendingTicket}]");
                    }

                    continue;
                }
            }

            return lookup;
        }

        public static string BuildBookingLookupKey(string lastName, string firstName)
        {
            return $"{NormalizeLastName(lastName)}/{NormalizeFirstName(firstName)}";
        }

        private static string NormalizeHtePassenger(string passenger)
        {
            int slash = passenger.IndexOf('/');

            if (slash < 0)
                return passenger.ToUpperInvariant();

            string last = passenger.Substring(0, slash);

            string first = passenger.Substring(slash + 1);

            return $"{NormalizeLastName(last)}/{NormalizeFirstName(first)}";
        }

        private static string NormalizeLastName(string lastName)
        {
            return (lastName ?? string.Empty)
                .Trim()
                .ToUpperInvariant();
        }

        private static string NormalizeFirstName(string firstName)
        {
            if (string.IsNullOrWhiteSpace(firstName))
                return string.Empty;

            firstName = firstName.Trim();

            int space = firstName.IndexOf(' ');

            if (space > 0)
                firstName = firstName.Substring(0, space);

            return firstName.ToUpperInvariant();
        }
    }
}