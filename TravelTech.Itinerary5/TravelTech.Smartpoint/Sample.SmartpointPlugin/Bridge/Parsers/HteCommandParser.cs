using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace TravelTech.Smartpoint.Bridge.Parsers
{
    internal static class HteCommandParser
    {
        public class TeCommand
        {
            public string Command { get; set; }

            public string PassengerName { get; set; }

            public string TicketNumber { get; set; }
        }

        public static List<TeCommand> Parse(ReadOnlyCollection<string> lines)
        {
            var result = new List<TeCommand>();

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string text = line.Trim();

                Match match = Regex.Match(
                    text,
                    @"\*(TE\d{3}).*?(\d{13}(?:-\d{3})?)$",
                    RegexOptions.IgnoreCase);

                if (!match.Success)
                    continue;

                string command = "*" + match.Groups[1].Value.ToUpper();

                string ticket = match.Groups[2].Value.Trim();

                int commandPos = text.IndexOf(command.Substring(1), StringComparison.OrdinalIgnoreCase);

                string passenger = "";

                if (commandPos >= 0)
                {
                    string remaining = text.Substring(commandPos + command.Length - 1);

                    int ticketPos = remaining.LastIndexOf(ticket, StringComparison.Ordinal);

                    if (ticketPos > 0)
                    {
                        passenger = remaining.Substring(0, ticketPos).Trim();
                    }
                }

                result.Add(new TeCommand
                {
                    Command = command,
                    PassengerName = passenger,
                    TicketNumber = ticket
                });
            }

            Debug.WriteLine("TE COMMANDS FOUND: " + result.Count);

            foreach (var item in result)
            {
                Debug.WriteLine($"{item.Command} -> {item.TicketNumber}");
            }

            return result;
        }
    }
}