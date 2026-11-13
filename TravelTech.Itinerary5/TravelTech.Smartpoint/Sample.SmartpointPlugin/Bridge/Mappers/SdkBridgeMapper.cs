using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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

                    Segment = MapSegment(
                        segment,
                        response.BaggageInfos,
                        response.BaggageFareQuoteInfos),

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

                ItineraryInvoiceNumber =
                    response.TicketDetails.ItineraryInvoiceNumber,

                Currency =
                    response.TicketDetails.Currency,

                Fare =
                    response.TicketDetails.Fare,

                TicketType =
                    response.TicketDetails.TicketType,

                VendorIssueDate =
                    response.TicketDetails.VendorIssueDate,

                // TicketInformation has no direct conjunction flag.
                // Infer it by comparing the base ticket number with
                // the last ticket number in the set.
                HasConjuctionTicket =
                    !string.IsNullOrWhiteSpace(
                        response.TicketDetails.LastTicketNumber) &&
                    !string.Equals(
                        response.TicketDetails.TicketNumber,
                        response.TicketDetails.LastTicketNumber,
                        StringComparison.OrdinalIgnoreCase)
            };

            // --------------------------------------------------------
            // Fare information from Travelport GeneralQuoteDetails
            // --------------------------------------------------------

            var quote = response.GeneralQuoteDetails;

            if (quote != null)
            {
                details.BaseFareCurrency =
                    quote.BaseFareCurrency;

                details.EquivalentCurrency =
                    quote.EquivalentCurrency;

                details.TotalCurrency =
                    quote.TotalCurrency;

                // Base Fare
                if (decimal.TryParse(
                    quote.BaseFare,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var baseFare))
                {
                    details.BaseFare =
                        baseFare /
                        (decimal)Math.Pow(
                            10,
                            quote.BaseFareDecimal);
                }

                // Equivalent Fare
                if (decimal.TryParse(
                    quote.EquivalentAmount,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var equivalentFare))
                {
                    details.EquivalentFare =
                        equivalentFare /
                        (decimal)Math.Pow(
                            10,
                            quote.EquivalentDecimal);
                }

                // Total Fare
                if (decimal.TryParse(
                    quote.TotalFare,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var totalFare))
                {
                    details.TotalFare =
                        totalFare /
                        (decimal)Math.Pow(
                            10,
                            quote.TotalFareDecimal);
                }

                // Total taxes
                if (quote.Taxes != null)
                {
                    foreach (var tax in quote.Taxes)
                    {
                        details.Taxes += (decimal)tax.Amount;
                    }
                }
            }

            // --------------------------------------------------------
            // Individual tax lines
            //
            // ETicketRetrievalResponse.ExpandedTaxes lists every tax
            // separately (GZ, KW, N4, YQ, YR ...). GeneralQuoteDetails.Taxes
            // only carries a summary (one real tax plus a combined "XT"
            // line), so it is used only when ExpandedTaxes is empty.
            // --------------------------------------------------------

            var taxLines =
                response.ExpandedTaxes != null && response.ExpandedTaxes.Count > 0
                    ? response.ExpandedTaxes
                    : quote?.Taxes;

            if (taxLines != null)
            {
                foreach (var tax in taxLines)
                {
                    details.TaxBreakdown.Add(new BridgeTaxLineItem
                    {
                        Code = tax.Code ?? "",
                        Amount = (decimal)tax.Amount
                    });
                }

                if (details.Taxes == 0)
                {
                    details.Taxes = details.TaxBreakdown.Sum(t => t.Amount);
                }
            }

            // --------------------------------------------------------
            // Full ticket number
            // --------------------------------------------------------

            details.FullTicketNumber =
                (details.AirlineCode ?? "") +
                (details.TicketNumber ?? "");

            return details;
        }


        //**************************************//
        //             MapSegment               //
        //**************************************//

        private static BridgeTicketSegment MapSegment(
            TicketSegmentInfo segment,
            IEnumerable<TicketBaggageInfo> baggageInfos,
            IEnumerable<TicketBaggageFareQuoteInfo> baggageFareQuoteInfos)
        {
            if (segment == null)
                return null;

            // Weight-based allowance lives in a completely separate SDK collection
            // from the piece-count allowance already on this segment
            // (BaggageAllowance/BaggageAllowanceCode below). Match by coupon number
            // falling within the baggage info's trip range. NOTE: every ticket
            // we've tested so far uses piece-concept ("P") allowance, and weight
            // typically only applies to weight-concept ("K") allowance - so
            // BaggageAllowanceValue may legitimately come back 0 for most/all
            // tickets. Logging here so this is easy to confirm either way rather
            // than silently guessing.
            var matchingBaggage = baggageInfos?.FirstOrDefault(b =>
                segment.CouponNumber >= b.TripStartSegmentNumber &&
                segment.CouponNumber <= b.TripEndSegmentNumber);

            Debug.WriteLine(
                $"BAGGAGE WEIGHT DIAGNOSTIC: Coupon={segment.CouponNumber} " +
                $"Match={(matchingBaggage != null)} " +
                $"Value=[{matchingBaggage?.BaggageAllowanceValue.ToString() ?? "N/A"}] " +
                $"Unit=[{matchingBaggage?.BaggageAllowanceUnit ?? "N/A"}] " +
                $"Type=[{matchingBaggage?.BaggageType ?? "N/A"}]");

            // TEMP DIAGNOSTIC - second, untried collection on the same SDK response.
            var matchingFareQuotes = baggageFareQuoteInfos?.Where(b =>
                segment.CouponNumber >= b.TripStartSegmentNumber &&
                segment.CouponNumber <= b.TripEndSegmentNumber);

            if (matchingFareQuotes != null && matchingFareQuotes.Any())
            {
                foreach (var q in matchingFareQuotes)
                {
                    Debug.WriteLine(
                        $"BAGGAGE FARE QUOTE DIAGNOSTIC: Coupon={segment.CouponNumber} " +
                        $"BagNum=[{q.BaggageNumber}] " +
                        $"WeightDimension=[{q.WeightDimension ?? "N/A"}] " +
                        $"Fee=[{q.BaggageFee}]");
                }
            }
            else
            {
                Debug.WriteLine(
                    $"BAGGAGE FARE QUOTE DIAGNOSTIC: Coupon={segment.CouponNumber} " +
                    $"no matching entries (collection null or empty)");
            }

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

                BaggageWeightValue = matchingBaggage?.BaggageAllowanceValue ?? 0,

                BaggageWeightUnit = matchingBaggage?.BaggageAllowanceUnit ?? "",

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