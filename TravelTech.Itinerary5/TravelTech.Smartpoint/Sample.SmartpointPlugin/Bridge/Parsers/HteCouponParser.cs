using System;
using System.Collections.Generic;

namespace TravelTech.Smartpoint.Bridge.Parsers
{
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

                if (text.StartsWith("USED ", StringComparison.OrdinalIgnoreCase) ||
                    text.StartsWith("OPEN ", StringComparison.OrdinalIgnoreCase))
                {
                    string[] parts = text.Split(
                        new[] { ' ' },
                        StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length == 0)
                        continue;

                    string status = parts[0];

                    int coupon;

                    if (int.TryParse(parts[parts.Length - 1], out coupon))
                    {
                        coupons[coupon] = status;
                    }
                }
            }

            return coupons;
        }
    }
}