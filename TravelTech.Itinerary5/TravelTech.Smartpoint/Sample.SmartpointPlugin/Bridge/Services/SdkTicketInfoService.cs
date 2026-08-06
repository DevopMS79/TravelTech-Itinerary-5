using System;
using System.Diagnostics;
using Travelport.Smartpoint.Helpers.UI;
using Travelport.TravelData;
using Travelport.TravelData.Air;
using Travelport.TravelData.Factory;

namespace TravelTech.Smartpoint.Services
{
    internal sealed class SdkTicketInfoService
    {
        public TicketInfo GetTicketInfo(
            Person person,
            string ticketType = "ElectronicTicket")
        {
            if (person == null)
                throw new ArgumentNullException(nameof(person));

            var te = UIHelper.Instance.CurrentTEControl;

            if (te?.Connection?.CommunicationFactory == null)
                return null;

            var factory =
                te.Connection.CommunicationFactory as GalileoFactory;

            if (factory == null)
                return null;

            Debug.WriteLine("================================");
            Debug.WriteLine("SDK TICKET INFO REQUEST");
            Debug.WriteLine("Passenger = " + person);
            Debug.WriteLine("TicketType = " + ticketType);
            Debug.WriteLine("================================");

            return factory.GetValidTicketInfoMods(
                person,
                ticketType);
        }

        public static Person CreatePerson(
            int passengerNumber,
            int firstNameNumber,
            int lastNameNumber)
        {
            return new Person
            {
                PassengerNumber = passengerNumber,
                FirstNameNumber = firstNameNumber,
                LastNameNumber = lastNameNumber
            };
        }

        public static void DumpTicketInfo(TicketInfo info)
        {
            if (info == null)
            {
                Debug.WriteLine("TicketInfo = NULL");
                return;
            }

            Debug.WriteLine("======================================");
            Debug.WriteLine("SDK TICKET INFO");
            Debug.WriteLine("======================================");

            if (info.TicketData == null)
            {
                Debug.WriteLine("TicketData = NULL");
                return;
            }

            foreach (var ticket in info.TicketData)
            {
                Debug.WriteLine("--------------------------------------");
                Debug.WriteLine("TicketNumber              = " + ticket.TicketNumber);
                Debug.WriteLine("LastTicketNumber          = " + ticket.LastTicketNumber);
                Debug.WriteLine("HasConjuctionTicket       = " + ticket.HasConjuctionTicket);
                Debug.WriteLine("ConjuctionTicketCount     = " + ticket.ConjuctionTicketCount);

                if (ticket.TicketSegments == null)
                    continue;

                foreach (var segment in ticket.TicketSegments)
                {
                    Debug.WriteLine("");
                    Debug.WriteLine("CouponNumber              = " + segment.CouponNumber);
                    Debug.WriteLine("Segment TicketNumber      = " + segment.TicketNumber);
                    Debug.WriteLine("Conjuction Sequence       = " + segment.ConjuctionTicketSequenceNumber);
                    Debug.WriteLine("Carrier                   = " + segment.CarrierCode);
                    Debug.WriteLine("Origin                    = " + segment.OriginAirport);
                    Debug.WriteLine("Destination               = " + segment.DestinationAirport);
                }
            }

            Debug.WriteLine("======================================");
        }
    }
}