using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeBooking
    {
        public string PNR { get; set; } = "";

        public string CreatedDate { get; set; } = "";

        // --------------------------------------------------------
        // Ticketing
        // --------------------------------------------------------

        public bool TicketHasBeenIssued { get; set; }

        public bool ETicketExists { get; set; }

        public string TicketIssuanceType { get; set; } = "";

        public string TicketActionDate { get; set; } = "";
    }
}