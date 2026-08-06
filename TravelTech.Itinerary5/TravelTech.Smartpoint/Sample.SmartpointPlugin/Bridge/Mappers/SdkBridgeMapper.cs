using System;
using System.Collections.Generic;
using System.Diagnostics;
using Travelport.TravelData;
using Travelport.TravelData.Air.Response;
using TravelTech.Smartpoint.Bridge.Models;
using TravelTech.Smartpoint.Bridge.Parsing;


namespace TravelTech.Smartpoint.Bridge.Mappers
{
    internal sealed class SdkBridgeMapper
    {
        public List<BridgeTicket> Map(
            ETicketRetrievalResponse response,
            string requestedTicketNumber)
        {
            if (response == null)
                throw new ArgumentNullException(nameof(response));

            var tickets = new List<BridgeTicket>();

            if (response.TicketSegments == null)
                return tickets;

            foreach (var segment in response.TicketSegments)
            {
                var type = segment.GetType();

                Debug.WriteLine("SDK MAPPER ENTERED");

                foreach (var prop in type.GetProperties())
                {
                    object value = null;

                    try
                    {
                        value = prop.GetValue(segment, null);   
                    }
                    catch
                    {
                    }

                    Debug.WriteLine(
                        $"{prop.Name} = {(value ?? "<null>")}");
                }

                var details = MapTicketDetails(response);

                // Use this coupon's OWN ticket number (segment.TicketNumber),
                // not the response-level base ticket number. In a conjunction
                // ticket, different coupons can be printed on different
                // physical documents, and segment.TicketNumber is what tells
                // you which one. Falls back to the base ticket number if the
                // SDK didn't return a segment-level number for some reason.
                string couponTicketNumber = !string.IsNullOrWhiteSpace(segment.TicketNumber)
                    ? (details?.AirlineCode ?? "") + segment.TicketNumber
                    : details?.FullTicketNumber;

                var ticket = new BridgeTicket
                {
                    TicketNumber = couponTicketNumber,

                    Coupon = segment.CouponNumber,

                    Airline = segment.CarrierCode,

                    Status = segment.CouponStatus,

                    TicketDetails = details,

                    Segment = MapSegment(segment),

                    ExchangeTickets = MapExchangeTickets(response)
                };

                tickets.Add(ticket);
            }

            return tickets;
        }

        //**************************************//
        //          MapTicketDetails            //
        //**************************************//

        private static BridgeTicketDetails MapTicketDetails(
            ETicketRetrievalResponse response)
        {
            if (response?.TicketDetails == null)
                return null;

            var details = new BridgeTicketDetails
            {
                TicketNumber = response.TicketDetails.TicketNumber,
                FullName = response.TicketDetails.FullName,
                AirlineCode = response.TicketDetails.AirlineCode,
                LastTicketNumber = response.TicketDetails.LastTicketNumber,
                ItineraryInvoiceNumber = response.TicketDetails.ItineraryInvoiceNumber,
                Currency = response.TicketDetails.Currency,
                Fare = response.TicketDetails.Fare,
                TicketType = response.TicketDetails.TicketType,
                VendorIssueDate = response.TicketDetails.VendorIssueDate,

                // TicketInformation has no direct conjunction flag - infer it
                // by comparing the base ticket number to the last ticket
                // number in the set. They differ only when there's more than
                // one document.
                HasConjuctionTicket = !string.IsNullOrWhiteSpace(response.TicketDetails.LastTicketNumber) &&
                    !string.Equals(
                        response.TicketDetails.TicketNumber,
                        response.TicketDetails.LastTicketNumber,
                        StringComparison.OrdinalIgnoreCase)
            };

            details.FullTicketNumber =
                (details.AirlineCode ?? "") +
                (details.TicketNumber ?? "");

            return details;
        }


        //**************************************//
        //             MapSegment               //
        //**************************************//

        private static BridgeTicketSegment MapSegment(
            TicketSegmentInfo segment)
        {
            if (segment == null)
                return null;

            return new BridgeTicketSegment
            {
                TicketNumber = segment.TicketNumber,

                ConjuctionTicketSequenceNumber = segment.ConjuctionTicketSequenceNumber,

                CarrierCode = segment.CarrierCode,

                OriginAirport = segment.OriginAirport,

                DestinationAirport = segment.DestinationAirport,

                FlightNumber = segment.FlightNumber,

                ClassOfService = segment.ClassOfService,

                FareBasisCode = segment.FareBasisCode,

                CouponStatus = segment.CouponStatus,

                DepartureDate = segment.DepartureDate,

                BaggageAllowance = segment.BaggageAllowance,

                BaggageAllowanceCode = segment.BaggageAllowanceCode,

                Currency = segment.Currency,

                CouponFare = segment.CouponFare,

                Route = segment.Route,

                IsOpenSegment = segment.IsOpenSegment
            };
        }


        //**************************************//
        //          MapExchangeTickets          //
        //**************************************//

        private static List<BridgeExchangeTicket> MapExchangeTickets(
            ETicketRetrievalResponse response)
        {
            var exchangeTickets = new List<BridgeExchangeTicket>();

            if (response?.ExchangeTickets == null)
                return exchangeTickets;

            foreach (var exchangeTicket in response.ExchangeTickets)
            {
                exchangeTickets.Add(new BridgeExchangeTicket
                {
                    OriginalTicketNumber = exchangeTicket.OriginalTicketNumber,

                    ConjunctiveTicketSuffix = exchangeTicket.ConjunctiveTicketSuffix,

                    ResidualAmount = exchangeTicket.ResidualAmount,

                    ResidualCurrency = exchangeTicket.ResidualCurrency
                });
            }

            return exchangeTickets;
        }
    }
}