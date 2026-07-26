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
                case "O":
                    return "Open";

                case "F":
                    return "Flown";

                case "C":
                    return "Checked In";

                case "E":
                    return "Exchanged";

                case "R":
                    return "Refunded";

                case "V":
                    return "Voided";

                case "S":
                    return "Suspended";

                case "A":
                    return "Airport Control";

                default:
                    return status;
            }
        }
    }
}