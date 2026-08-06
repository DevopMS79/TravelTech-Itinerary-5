using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Smartpoint
{
    internal static class TicketStatusMapper
    {
        public static string Map(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return "Unknown";

            switch (status.Trim().ToUpperInvariant())
            {
                // Single-letter SDK codes
                case "O":
                    return "OPEN";

                case "F":
                    return "FLOWN";

                case "C":
                    return "CHECKED IN";

                case "E":
                    return "EXCHANGED";

                case "R":
                    return "REFUNDED";

                case "V":
                    return "VOID";

                case "S":
                    return "SUSPENDED";

                case "A":
                    return "AIRPORT CONTROL";

                case "HK": case "KK": 
                    return "OPEN";

                // Full coupon statuses from HTE
                case "OPEN":
                case "USED":
                case "VOID":
                case "EXCH":
                case "EXCHANGED":
                case "REFUND":
                case "REFUNDED":
                case "FLOWN":
                case "CHECKED":
                case "CHECKEDIN":
                case "CHECKED-IN":
                case "SUSPENDED":
                    return status.Trim().ToUpperInvariant();

                // Preserve any future SDK status we don't explicitly know
                default:
                    return status.Trim().ToUpperInvariant();
            }
        }
    }
}