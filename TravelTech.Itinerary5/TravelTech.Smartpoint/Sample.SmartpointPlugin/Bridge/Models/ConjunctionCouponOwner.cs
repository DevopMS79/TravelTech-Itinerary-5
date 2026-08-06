using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public sealed class ConjunctionCouponOwner
    {
        public string TicketNumber { get; set; }

        public string CarrierCode { get; set; }

        public int CouponNumber { get; set; }

        public int FlightNumber { get; set; }

        public string OriginAirport { get; set; }

        public string DestinationAirport { get; set; }
    }
}