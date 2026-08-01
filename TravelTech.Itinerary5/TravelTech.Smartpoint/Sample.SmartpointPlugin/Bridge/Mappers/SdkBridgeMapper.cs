using System;
using System.Collections.Generic;
using Travelport.TravelData;
using Travelport.TravelData.Air.Response;
using TravelTech.Smartpoint.Bridge.Models;


namespace TravelTech.Smartpoint.Bridge.Mappers
{
    internal sealed class SdkBridgeMapper
    {
        public List<BridgeTicket> Map(
            ETicketRetrievalResponse response)
        {
            if (response == null)
                throw new ArgumentNullException(nameof(response));

            var tickets = new List<BridgeTicket>();

            if (response.TicketSegments == null)
                return tickets;

            foreach (var segment in response.TicketSegments)
            {
                var ticket = new BridgeTicket
                {
                    TicketNumber = response.TicketDetails?.TicketNumber,

                    Coupon = segment.CouponNumber,

                    Airline = segment.CarrierCode,

                    Status = segment.CouponStatus,

                    TicketDetails = MapTicketDetails(response),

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

            return new BridgeTicketDetails
            {
                TicketNumber = response.TicketDetails.TicketNumber,
                FullName = response.TicketDetails.FullName,
                AirlineCode = response.TicketDetails.AirlineCode,
                LastTicketNumber = response.TicketDetails.LastTicketNumber,
                ItineraryInvoiceNumber = response.TicketDetails.ItineraryInvoiceNumber,
                Currency = response.TicketDetails.Currency,
                Fare = response.TicketDetails.Fare,
                TicketType = response.TicketDetails.TicketType,
                VendorIssueDate = response.TicketDetails.VendorIssueDate
            };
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