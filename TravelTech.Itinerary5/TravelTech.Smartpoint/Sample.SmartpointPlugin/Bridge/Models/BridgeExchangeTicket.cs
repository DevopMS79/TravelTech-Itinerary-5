using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeExchangeTicket
    {
        public string OriginalTicketNumber { get; set; }

        public string ConjunctiveTicketSuffix { get; set; }

        public string ResidualAmount { get; set; }

        public string ResidualCurrency { get; set; }
    }
}
