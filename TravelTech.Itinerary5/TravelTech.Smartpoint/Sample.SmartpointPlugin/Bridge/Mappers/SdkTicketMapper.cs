using System;
using System.Collections.Generic;
using Travelport.TravelData;
using Travelport.TravelData.Air.Response;
using TravelTech.Smartpoint.Bridge.Parsers;

namespace TravelTech.Smartpoint.Bridge.Mappers
{
    internal sealed class SdkTicketMapper
    {
        public List<HteCouponInfo> Map(ETicketRetrievalResponse response)
        {
            if (response == null)
                throw new ArgumentNullException(nameof(response));

            var coupons = new List<HteCouponInfo>();

            if (response.TicketSegments == null)
                return coupons;

            foreach (TicketSegmentInfo segment in response.TicketSegments)
            {
                var coupon = new HteCouponInfo
                {
                    TicketNumber = response.TicketDetails?.TicketNumber,
                    Coupon = segment.CouponNumber,
                    Status = segment.CouponStatus,
                    Airline = segment.CarrierCode,
                    FlightNumber = segment.FlightNumber.ToString()
                };

                System.Diagnostics.Debug.WriteLine(
                    $"SDK => Ticket={coupon.TicketNumber}, " +
                    $"Coupon={coupon.Coupon}, " +
                    $"Status={coupon.Status}, " +
                    $"Carrier={coupon.Airline}, " +
                    $"Flight={coupon.FlightNumber}");

                coupons.Add(coupon);
            }

            return coupons;
        }
    }
}