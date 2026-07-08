using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeService
    {
        public string Code { get; set; }

        public string Status { get; set; }

        public string VendorCode { get; set; }

        public string PassengerName { get; set; }

        public string RawText { get; set; }

        public string PassportNumber { get; set; }

        public string Nationality { get; set; }

        public string PassportExpiry { get; set; }

        public string Email { get; set; }

        public string Mobile { get; set; }

        //public bool IsParsedCorrectly { get; set; }

    }
}