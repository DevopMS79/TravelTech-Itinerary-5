using System;
using System.Collections.Generic;
using System.Diagnostics;
using Travelport.Smartpoint.Helpers.UI;
using Travelport.TravelData.Air.Request;
using Travelport.TravelData.Air.Response;
using Travelport.TravelData.Factory;

namespace TravelTech.Smartpoint.Services
{
    internal sealed class SdkTicketRetrievalService
    {
        private const bool EnableSdkDiagnostics = true;

        private static readonly Dictionary<string, ETicketRetrievalResponse> _cache =
            new Dictionary<string, ETicketRetrievalResponse>();
        public ETicketRetrievalResponse GetTicket(string ticketNumber)
        {
            if (string.IsNullOrWhiteSpace(ticketNumber))
            {               
                return null;
            }

            // Normalize conjunction ticket numbers.
            int dashIndex = ticketNumber.IndexOf('-');
            if (dashIndex > 0)
            {
                ticketNumber = ticketNumber.Substring(0, dashIndex);
            }

            ETicketRetrievalResponse cachedResponse;

            if (_cache.TryGetValue(ticketNumber, out cachedResponse))
            {
                Debug.WriteLine("SDK CACHE HIT : " + ticketNumber);
                return cachedResponse;
            }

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

            var response = factory.GetETicketRetrievalMods(request);

            // Only cache genuinely successful responses. A response can be
            // non-null but still represent a host-side failure (e.g. wrong
            // PCC emulation -> "RESTRICTED", or a since-corrected error) -
            // response.TicketDetails is null and/or ErrorCode is set in
            // that case. Caching those would permanently poison this
            // ticket number for the rest of the plugin's lifetime, even
            // after the underlying problem (e.g. wrong PCC) is fixed and a
            // fresh call would succeed.
            bool isUsableResponse =
                response != null &&
                response.TicketDetails != null &&
                string.IsNullOrEmpty(response.ErrorCode);

            if (isUsableResponse)
            {
                _cache[ticketNumber] = response;

                if (EnableSdkDiagnostics)
                {
                    DumpSdkResponse(response);
                }
            }
            else if (response != null && EnableSdkDiagnostics)
            {
                Debug.WriteLine(
                    "SDK RESPONSE NOT CACHED (error/empty) : " +
                    ticketNumber + " | ErrorCode=" + response.ErrorCode +
                    " ErrorMessage=" + response.ErrorMessage);
            }

            return response;
        }

        // Call this once at the start of each fresh itinerary build (not
        // per-ticket) to guard against cross-run staleness - e.g. a ticket
        // that was voided, reissued, or exchanged between two separate TT5
        // runs in the same SmartPoint session.
        public static void ClearCache()
        {
            _cache.Clear();
        }

        private static void DumpSdkResponse(
            ETicketRetrievalResponse sdkResponse)
        {
            if (sdkResponse.ExchangeTickets == null)
            {
                Debug.WriteLine("SDK ExchangeTickets = NULL");
            }
            else
            {
                Debug.WriteLine("SDK ExchangeTickets Count = " + sdkResponse.ExchangeTickets.Count);

                int index = 1;

                foreach (var exchangeTicket in sdkResponse.ExchangeTickets)
                {
                    Debug.WriteLine("");
                    Debug.WriteLine("===== SDK ExchangeTicket #" + index + " =====");
                    Debug.WriteLine("OriginalTicketNumber    = " + exchangeTicket.OriginalTicketNumber);
                    Debug.WriteLine("ConjunctiveTicketSuffix = " + exchangeTicket.ConjunctiveTicketSuffix);
                    Debug.WriteLine("ResidualAmount          = " + exchangeTicket.ResidualAmount);
                    Debug.WriteLine("ResidualCurrency        = " + exchangeTicket.ResidualCurrency);
                    Debug.WriteLine("================================");

                    index++;
                }
            }

            Debug.WriteLine("===== SDK RESPONSE TYPE INSPECTION =====");

            var type = sdkResponse.GetType();

            foreach (var prop in type.GetProperties())
            {
                object value = null;

                try
                {
                    value = prop.GetValue(sdkResponse, null);
                }
                catch
                {
                }

                Debug.WriteLine(
                    prop.Name + " = " +
                    (value == null ? "<null>" : value.GetType().FullName));
            }

            Debug.WriteLine("=======================================");
        }
    }

}