using System.Collections.Generic;
using System.Collections.ObjectModel;
using Travelport.Smartpoint.Helpers.UI;


namespace TravelTech.Smartpoint.Services
{
    internal class HostCommandService
    {
        public ReadOnlyCollection<string> Execute(string command)
        {
            var te = UIHelper.Instance.CurrentTEControl;

            if (te?.Connection?.CommunicationFactory == null)
            {
                return new ReadOnlyCollection<string>(
                    new List<string>());
            }

            return te.Connection.CommunicationFactory.SendTerminalCommand(command);
        }
    }
}