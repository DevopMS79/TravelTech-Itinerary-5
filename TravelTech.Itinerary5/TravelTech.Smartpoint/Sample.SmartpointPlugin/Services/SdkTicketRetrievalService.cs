using System;
using System.Diagnostics;
using Travelport.Smartpoint.Helpers.UI;

using Travelport.TravelData.Air.Request;
using Travelport.TravelData.Air.Response;
using Travelport.TravelData.Factory;

namespace TravelTech.Smartpoint.Services
{
    internal sealed class SdkTicketRetrievalService
    {
        public ETicketRetrievalResponse GetTicket(string ticketNumber)
        {
            if (string.IsNullOrWhiteSpace(ticketNumber))
                throw new ArgumentNullException(nameof(ticketNumber));

            var te = UIHelper.Instance.CurrentTEControl;

            if (te?.Connection?.CommunicationFactory == null)
                return null;

            var factory =
                te.Connection.CommunicationFactory as GalileoDesktopFactory;

            if (factory == null)
                return null;

            var request = new ETicketRetrievalRequest
            {
                TicketNumber = ticketNumber
            };

            Debug.WriteLine("================================");
            Debug.WriteLine("SDK REQUEST");
            Debug.WriteLine("Ticket = [" + request.TicketNumber + "]");
            Debug.WriteLine("================================");

            return factory.GetETicketRetrievalMods(request);
        }
    }
}