using System;
using System.Collections.Generic;

namespace TravelTech.Smartpoint.Bridge.Parsers
{
    internal static class HteParser
    {
        public static Dictionary<string, string> Parse(IEnumerable<string> lines)
        {
            var lookup = new Dictionary<string, string>();

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                if (text.StartsWith("ELECTRONIC", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (text.StartsWith("NAME", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (text.StartsWith("END", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!text.StartsWith(">*TE"))
                    continue;

                int firstSpace = text.IndexOf(' ');

                if (firstSpace < 0)
                    continue;

                text = text.Substring(firstSpace).Trim();

                int lastSpace = text.LastIndexOf(' ');

                if (lastSpace < 0)
                    continue;

                string passenger = text.Substring(0, lastSpace).Trim();
                string ticket = text.Substring(lastSpace + 1).Trim();

                lookup[NormalizeHtePassenger(passenger)] = ticket;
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