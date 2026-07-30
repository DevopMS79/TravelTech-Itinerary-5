using System;
using System.Collections.Generic;
using System.Diagnostics;
using TravelTech.Smartpoint.Bridge.Models;


namespace TravelTech.Smartpoint.Bridge.Parsers
{
    
    internal static class HtdParser
    {
        public static List<BridgeTicket> ParseDetailed(IEnumerable<string> lines)
        {
            var relations = new List<BridgeTicket>();

            BridgeTicket currentRelation = null;

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                if (text.StartsWith("XK "))
                {
                    currentRelation = new BridgeTicket();

                    string[] fields = text.Split('/');

                    currentRelation.PassengerName = fields[0]
                        .Replace("XK", "")
                        .Trim();

                    if (fields.Length > 2)
                    {
                        currentRelation.TicketNumber = fields[2].Trim();
                    }

                    relations.Add(currentRelation);

                    Debug.WriteLine("HTD Ticket = " + currentRelation.TicketNumber);

                    continue;
                }

                if (text.StartsWith("AT ") && currentRelation != null)
                {
                    if (text.Contains("/FEX"))
                    {
                        int fexIndex = text.IndexOf("/FEX", StringComparison.OrdinalIgnoreCase);

                        if (fexIndex >= 0)
                        {
                            int start = fexIndex + 4;

                            int end = text.IndexOf('/', start);

                            if (end < 0)
                            {
                                end = text.Length;
                            }

                            currentRelation.OriginalIssue = text.Substring(start, end - start).Trim();

                            currentRelation.ExchangedFor = currentRelation.TicketNumber;

                            Debug.WriteLine(
                                "HTD Exchange: " +
                                currentRelation.OriginalIssue +
                                " -> " +
                                currentRelation.TicketNumber);
                        }
                    }

                    continue;
                }

            }

            return relations;
        }
    }
}