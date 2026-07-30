using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Travelport.Smartpoint.Helpers.UI;


namespace TravelTech.Smartpoint.Services
{
    internal class HostCommandService
    {
        public ReadOnlyCollection<string> Execute(string command)
        {
            var te = UIHelper.Instance.CurrentTEControl;

            var typeName = te?.Connection?.CommunicationFactory == null
                ? "CommunicationFactory = NULL"
                : te.Connection.CommunicationFactory.GetType().FullName;

            System.Windows.MessageBox.Show(typeName);

            if (te?.Connection?.CommunicationFactory == null)
            {
                return new ReadOnlyCollection<string>(new List<string>());
            }

            var allLines = new List<string>();

            var page = te.Connection.CommunicationFactory.SendTerminalCommand(command);

            while (true)
            {
                if (page == null || page.Count == 0)
                    break;

                allLines.AddRange(page);

                // Stop if we've reached the information we need.
                if (allLines.Any(l => l.Contains("ORIGINAL ISSUE")) ||
                    allLines.Any(l => l.Contains("EXCHANGED FOR")) ||
                    allLines.Any(l => l.StartsWith("RLOC")))
                {
                    break;
                }

                // Ask for next page.
                var nextPage = te.Connection.CommunicationFactory.SendTerminalCommand("MD");

                if (nextPage == null || nextPage.Count == 0)
                    break;

                // Stop if host returned the same page again.
                if (page.SequenceEqual(nextPage))
                    break;

                // Stop on invalid/end.
                if (nextPage.Any(l => l.Contains("INVALID")))
                    break;

                page = nextPage;
            }

            return new ReadOnlyCollection<string>(allLines);
        }
    }
}